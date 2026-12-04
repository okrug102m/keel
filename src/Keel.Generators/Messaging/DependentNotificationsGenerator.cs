using System.Collections.Immutable;
using System.Text;
using Keel.Generators.Infrastructure;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Keel.Generators.Messaging;

/// <summary>
/// Turns <c>[DependsOn]</c> into one override of <c>BindableBase.RaiseDependentNotifications</c> per type:
/// the map from a source to the members that depend on it is built here, at compile time, so a change that
/// does not come from a setter still updates the computed members.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class DependentNotificationsGenerator : IIncrementalGenerator
{
    private const string AttributeMetadataName = "Keel.Attributes.DependsOnAttribute";
    private const string RelayCommandMetadataName = "Keel.Attributes.CommandAttribute";
    private const string ObservableMetadataName = "Keel.Attributes.ObservableAttribute";
    private const string NotifyPropertyChangedMetadataName = "System.ComponentModel.INotifyPropertyChanged";
    private const string NotifyCollectionChangedMetadataName = "System.Collections.Specialized.INotifyCollectionChanged";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var members = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                AttributeMetadataName,
                static (node, _) => node is PropertyDeclarationSyntax or MethodDeclarationSyntax,
                static (syntaxContext, _) => CreateModel(syntaxContext))
            .Where(static model => model is not null)
            .Collect();

        context.RegisterSourceOutput(members, static (productionContext, items) => Emit(productionContext, items!));
    }

    private static DependentMember? CreateModel(GeneratorAttributeSyntaxContext context)
    {
        var containingType = context.TargetSymbol.ContainingType;
        var key = containingType.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var location = Location(context.TargetNode);

        if (!TypeWriter.IsPartial(containingType))
        {
            return DependentMember.Failed(key, Diagnostics.TypeMustBePartial, location, TypeWriter.DisplayName(containingType));
        }

        if (!TypeWriter.ValidateOwner(containingType, out var ownerError, out var ownerArguments))
        {
            return DependentMember.Failed(key, ownerError!, location, ownerArguments);
        }

        if (!TypeWriter.HasSetProperty(containingType))
        {
            return DependentMember.Failed(key, Diagnostics.TypeHasNoSetProperty, location, TypeWriter.DisplayName(containingType));
        }

        var (memberName, isCommand, error) = Target(context);

        if (error is not null)
        {
            return DependentMember.Failed(key, error, location, context.TargetSymbol.Name);
        }

        var sources = Sources(context.Attributes, containingType);

        if (sources.Length == 0)
        {
            return DependentMember.Failed(key, Diagnostics.DependencyListIsEmpty, location, memberName);
        }

        List<string> notifiable = [];

        foreach (var source in sources)
        {
            if (!HasMember(containingType, source))
            {
                return DependentMember.Failed(
                  key,
                  Diagnostics.UnknownDependencySource,
                  location,
                  source,
                  TypeWriter.DisplayName(containingType));
            }

            // A bare field raises nothing: either it is [Observable], or the dependency is meaningless.
            if (IsPlainField(containingType, source))
            {
                return DependentMember.Failed(
                  key,
                  Diagnostics.DependencySourceIsNotObservable,
                  location,
                  source,
                  TypeWriter.DisplayName(containingType));
            }

            if (ImplementsNotifyPropertyChanged(containingType, source))
            {
                notifiable.Add(source);
            }
        }

        return new DependentMember(
            TypeKey: key,
            Namespace: containingType.ContainingNamespace.IsGlobalNamespace
                ? null
                : containingType.ContainingNamespace.ToDisplayString(),
            Headers: TypeWriter.Headers(containingType),
            TypeName: TypeWriter.DisplayName(containingType),
            MemberName: memberName,
            IsCommand: isCommand,
            Sources: sources,
            NotifiableSources: notifiable.ToImmutableArray(),
            Location: location,
            Error: null,
            ErrorArguments: ImmutableArray<string>.Empty);
    }

    /// <summary>
    /// Name of the member that gets notified: a property keeps its name, a method becomes the command the
    /// <c>[Command]</c> generator creates for it.
    /// </summary>
    private static (string Name, bool IsCommand, DiagnosticDescriptor? Error) Target(GeneratorAttributeSyntaxContext context)
    {
        if (context.TargetSymbol is IPropertySymbol property)
        {
            return (property.Name, false, null);
        }

        if (context.TargetSymbol is not IMethodSymbol method)
        {
            return (string.Empty, false, null);
        }

        var isCommand = method.GetAttributes()
            .Any(attribute => attribute.AttributeClass?.ToDisplayString() == RelayCommandMetadataName);

        return (TypeWriter.CommandNameFor(method.Name), true, isCommand ? null : Diagnostics.DependencyTargetIsNotACommand);
    }

    private static ImmutableArray<string> Sources(ImmutableArray<AttributeData> attributes, INamedTypeSymbol type)
    {
        List<string> sources = [];

        foreach (var attribute in attributes)
        {
            if (attribute.ConstructorArguments.Length != 1
              || attribute.ConstructorArguments[0].Kind != TypedConstantKind.Array)
            {
                continue;
            }

            foreach (var argument in attribute.ConstructorArguments[0].Values)
            {
                if (argument.Value is string name)
                {
                    var normalized = NormalizeSource(type, name);

                    if (!sources.Contains(normalized, StringComparer.Ordinal))
                    {
                        sources.Add(normalized);
                    }
                }
            }
        }

        return sources.ToImmutableArray();
    }

    private static string NormalizeSource(INamedTypeSymbol type, string name)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (var field in current.GetMembers(name).OfType<IFieldSymbol>())
            {
                if (TypeWriter.CanBeReferencedFrom(field, type)
                  && field.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == ObservableMetadataName))
                {
                    return TypeWriter.PropertyNameFor(field.Name);
                }
            }
        }

        return name;
    }

    /// <summary>
    /// True when the source is a field of the type that is not <c>[Observable]</c>: nothing ever raises a
    /// notification for it, so a dependency on it would never fire.
    /// </summary>
    private static bool IsPlainField(INamedTypeSymbol type, string name)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (var field in current.GetMembers(name).OfType<IFieldSymbol>())
            {
                if (TypeWriter.CanBeReferencedFrom(field, type)
                  && !field.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == ObservableMetadataName))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// True when the source member is of a type whose changes can be observed through an interface — an object
    /// that raises <see cref="System.ComponentModel.INotifyPropertyChanged"/> or a collection that raises
    /// <see cref="System.Collections.Specialized.INotifyCollectionChanged"/> — so a change inside it reaches
    /// the dependent members.
    /// </summary>
    private static bool ImplementsNotifyPropertyChanged(INamedTypeSymbol type, string name)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (var member in current.GetMembers(name))
            {
                if (member is not (IPropertySymbol or IFieldSymbol))
                {
                    continue;
                }

                // A private member of a base type is not reachable from the generated part.
                if (!TypeWriter.CanBeReferencedFrom(member, type))
                {
                    continue;
                }

                var memberType = member is IPropertySymbol property ? property.Type : ((IFieldSymbol)member).Type;

                if (IsNotifiable(memberType))
                {
                    return true;
                }
            }

            // An [Observable] field becomes a property: the property does not exist in this compilation yet, so
            // the name is matched by the same rule the generator will use to create it.
            foreach (var field in current.GetMembers().OfType<IFieldSymbol>())
            {
                if (!string.Equals(TypeWriter.PropertyNameFor(field.Name), name, StringComparison.Ordinal))
                {
                    continue;
                }

                // The generated property is public even when the field is private in a base type.
                if (field.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == ObservableMetadataName)
                  && IsNotifiable(field.Type))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// True when the type itself implements an interface that reports its changes, so its changes can be
    /// observed without any reflection.
    /// </summary>
    private static bool IsNotifiable(ITypeSymbol type)
    {
        return type.AllInterfaces.Any(candidate =>
        {
            var name = candidate.ToDisplayString();

            return name == NotifyPropertyChangedMetadataName || name == NotifyCollectionChangedMetadataName;
        });
    }

    private static bool HasMember(INamedTypeSymbol type, string name)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (var member in current.GetMembers(name))
            {
                if (member is IPropertySymbol or IFieldSymbol
                  && TypeWriter.CanBeReferencedFrom(member, type))
                {
                    return true;
                }
            }

            // The property of an [Observable] field does not exist in this compilation yet: generators do not see
            // each other's output, so the name is checked by the same rule that will produce it.
            foreach (var field in current.GetMembers().OfType<IFieldSymbol>())
            {
                if (string.Equals(TypeWriter.PropertyNameFor(field.Name), name, StringComparison.Ordinal)
                  && field.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == ObservableMetadataName))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static Location? Location(SyntaxNode node)
    {
        return node switch
        {
            PropertyDeclarationSyntax property => property.Identifier.GetLocation(),
            MethodDeclarationSyntax method => method.Identifier.GetLocation(),
            _ => null,
        };
    }

    private static void Emit(SourceProductionContext context, ImmutableArray<DependentMember?> models)
    {
        foreach (var group in models
          .Where(model => model is not null)
          .Select(model => model!)
          .GroupBy(model => model.TypeKey, StringComparer.Ordinal)
          .OrderBy(group => group.Key, StringComparer.Ordinal))
        {
            List<DependentMember> members = [];

            foreach (var model in group)
            {
                if (model.Error is not null)
                {
                    context.ReportDiagnostic(Diagnostic.Create(model.Error, model.Location, model.ErrorArguments.ToArray()));
                    continue;
                }

                // One member may be declared twice: two notification lines for it are not needed.
                if (!members.Any(member => string.Equals(member.MemberName, model.MemberName, StringComparison.Ordinal)))
                {
                    members.Add(model);
                }
            }

            if (members.Count > 0)
            {
                Write(context, members);
            }
        }
    }

    private static void Write(SourceProductionContext context, List<DependentMember> members)
    {
        var type = members[0];
        var ordered = members.OrderBy(member => member.MemberName, StringComparer.Ordinal).ToArray();
        var source = new StringBuilder();

        source.AppendLine("// <auto-generated/>");
        source.AppendLine("#nullable enable");
        source.AppendLine();
        WriteTypeOpening(source, type.Namespace, type.Headers);
        source.AppendLine("    protected override bool HasDependents => true;");
        source.AppendLine();
        WriteSourceSubscriptions(source, ordered);
        source.AppendLine("    protected override void RaiseDependentNotifications(string? propertyName)");
        source.AppendLine("    {");
        source.AppendLine("        base.RaiseDependentNotifications(propertyName);");
        source.AppendLine();
        source.AppendLine("        // An empty name means everything changed: notify every dependent member of the type.");
        source.AppendLine("        if (string.IsNullOrEmpty(propertyName))");
        source.AppendLine("        {");

        foreach (var member in ordered)
        {
            WriteNotification(source, member, "            ");
        }

        source.AppendLine("            return;");
        source.AppendLine("        }");
        source.AppendLine();
        source.AppendLine("        switch (propertyName)");
        source.AppendLine("        {");

        foreach (var name in ordered.SelectMany(member => member.Sources).Distinct(StringComparer.Ordinal).OrderBy(name => name, StringComparer.Ordinal))
        {
            source.Append("            case \"").Append(name).AppendLine("\":");

            foreach (var member in ordered.Where(member => member.Sources.Contains(name, StringComparer.Ordinal)))
            {
                WriteNotification(source, member, "                ");
            }

            source.AppendLine("                break;");
        }

        source.AppendLine("        }");
        source.AppendLine("    }");
        WriteTypeClosing(source, type.Headers.Count);

        var hintName = type.TypeName.Replace('<', '_').Replace('>', '_') + ".DependentNotifications.g.cs";
        context.AddSource(hintName, SourceText.From(source.ToString(), Encoding.UTF8));
    }

    /// <summary>
    /// Emits the subscription to nested sources: a member that itself raises
    /// <see cref="System.ComponentModel.INotifyPropertyChanged"/> is observed through the interface, so a change
    /// inside it reaches the members that depend on it.
    /// </summary>
    private static void WriteSourceSubscriptions(StringBuilder source, DependentMember[] ordered)
    {
        var sources = ordered
          .SelectMany(member => member.NotifiableSources)
          .Distinct(StringComparer.Ordinal)
          .OrderBy(name => name, StringComparer.Ordinal)
          .ToArray();

        if (sources.Length == 0)
        {
            return;
        }

        source.AppendLine("    protected override void SubscribeDependentSources()");
        source.AppendLine("    {");
        source.AppendLine("        base.SubscribeDependentSources();");

        foreach (var name in sources)
        {
            source.Append("        SubscribeToSource(nameof(").Append(name).Append("), ").Append(name).AppendLine(");");
        }

        source.AppendLine("    }");
        source.AppendLine();
    }

    private static void WriteNotification(StringBuilder source, DependentMember member, string indent)
    {
        source.Append(indent)
          .Append("if (MarkDependentNotified(nameof(").Append(member.MemberName).Append("))) { ");

        if (member.IsCommand)
        {
            // The command property is lazy: reading it creates the command, and that is expected.
            source.Append(member.MemberName).Append(".NotifyCanExecuteChanged(); }");
        }
        else
        {
            source.Append("OnPropertyChanged(nameof(").Append(member.MemberName).Append(")); }");
        }

        source.AppendLine();
    }

    private static void WriteTypeOpening(StringBuilder source, string? @namespace, EquatableArray<string> headers)
    {
        if (@namespace is not null)
        {
            source.Append("namespace ").Append(@namespace).AppendLine(";");
            source.AppendLine();
        }

        foreach (var header in headers)
        {
            source.Append(header).AppendLine();
            source.AppendLine("{");
        }
    }

    private static void WriteTypeClosing(StringBuilder source, int depth)
    {
        for (var index = 0; index < depth; index++)
        {
            source.AppendLine("}");
        }
    }

    /// <summary>
    /// One dependent member, or a diagnostic when the declaration cannot work.
    /// </summary>
    internal sealed record DependentMember(
        string TypeKey,
        string? Namespace,
        EquatableArray<string> Headers,
        string TypeName,
        string MemberName,
        bool IsCommand,
        EquatableArray<string> Sources,
        EquatableArray<string> NotifiableSources,
        LocationRef Location,
        DiagnosticDescriptor? Error,
        EquatableArray<string> ErrorArguments)
    {
        public static DependentMember Failed(
          string typeKey,
          DiagnosticDescriptor error,
          Location? location,
          params string[] arguments)
        {
            return new DependentMember(
                typeKey,
                null,
                ImmutableArray<string>.Empty,
                string.Empty,
                string.Empty,
                false,
                ImmutableArray<string>.Empty,
                ImmutableArray<string>.Empty,
                location,
                error,
                arguments.ToImmutableArray());
        }
    }
}
