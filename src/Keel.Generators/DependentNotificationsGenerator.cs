using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Keel.Generators;

/// <summary>
/// Turns <c>[DependsOn]</c> into one override of <c>BindableBase.RaiseDependentNotifications</c> per type:
/// the map from a source to the members that depend on it is built here, at compile time, so a change that
/// does not come from a setter still updates the computed members.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class DependentNotificationsGenerator : IIncrementalGenerator
{
    private const string AttributeMetadataName = "Keel.Attributes.DependsOnAttribute";
    private const string RelayCommandMetadataName = "Keel.Attributes.RelayCommandAttribute";
    private const string ObservableMetadataName = "Keel.Attributes.ObservableAttribute";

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

        if (!TypeWriter.HasSetProperty(containingType))
        {
            return DependentMember.Failed(key, Diagnostics.TypeHasNoSetProperty, location, TypeWriter.DisplayName(containingType));
        }

        var (memberName, isCommand, error) = Target(context);

        if (error != null)
        {
            return DependentMember.Failed(key, error, location, context.TargetSymbol.Name);
        }

        var sources = Sources(context.Attributes);

        if (sources.Length == 0)
        {
            return DependentMember.Failed(key, Diagnostics.DependencyListIsEmpty, location, memberName);
        }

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
            Location: location,
            Error: null,
            ErrorArguments: ImmutableArray<string>.Empty);
    }

    /// <summary>
    /// Name of the member that gets notified: a property keeps its name, a method becomes the command the
    /// <c>[RelayCommand]</c> generator creates for it.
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

    private static ImmutableArray<string> Sources(ImmutableArray<AttributeData> attributes)
    {
        var sources = new List<string>();

        foreach (var attribute in attributes)
        {
            if (attribute.ConstructorArguments.Length != 1
              || attribute.ConstructorArguments[0].Kind != TypedConstantKind.Array)
            {
                continue;
            }

            foreach (var argument in attribute.ConstructorArguments[0].Values)
            {
                if (argument.Value is string name && !sources.Contains(name, StringComparer.Ordinal))
                {
                    sources.Add(name);
                }
            }
        }

        return sources.ToImmutableArray();
    }

    private static bool HasMember(INamedTypeSymbol type, string name)
    {
        for (var current = type; current != null; current = current.BaseType)
        {
            foreach (var member in current.GetMembers(name))
            {
                if (member is IPropertySymbol or IFieldSymbol)
                {
                    return true;
                }
            }

            // Свойство из [Observable]-поля в этой компиляции ещё не существует: генераторы не видят
            // вывод друг друга, поэтому имя проверяется по тому же правилу, по которому оно появится.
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
          .Where(model => model != null)
          .Select(model => model!)
          .GroupBy(model => model.TypeKey, StringComparer.Ordinal)
          .OrderBy(group => group.Key, StringComparer.Ordinal))
        {
            var members = new List<DependentMember>();

            foreach (var model in group)
            {
                if (model.Error != null)
                {
                    context.ReportDiagnostic(Diagnostic.Create(model.Error, model.Location, model.ErrorArguments.ToArray()));
                    continue;
                }

                // Один член может быть объявлен дважды: две строки уведомления на него не нужны.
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
        source.AppendLine("    protected override void RaiseDependentNotifications(string? propertyName)");
        source.AppendLine("    {");
        source.AppendLine("        base.RaiseDependentNotifications(propertyName);");
        source.AppendLine();
        source.AppendLine("        // Пустое имя значит «изменилось всё»: уведомляем каждый зависимый член типа.");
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
        WriteTypeClosing(source, type.Headers.Length);

        var hintName = type.TypeName.Replace('<', '_').Replace('>', '_') + ".DependentNotifications.g.cs";
        context.AddSource(hintName, SourceText.From(source.ToString(), Encoding.UTF8));
    }

    private static void WriteNotification(StringBuilder source, DependentMember member, string indent)
    {
        source.Append(indent)
          .Append("if (MarkDependentNotified(nameof(").Append(member.MemberName).Append("))) { ");

        if (member.IsCommand)
        {
            // Свойство команды ленивое: обращение к нему создаёт команду, и это ожидаемо.
            source.Append(member.MemberName).Append(".NotifyCanExecuteChanged(); }");
        }
        else
        {
            source.Append("OnPropertyChanged(nameof(").Append(member.MemberName).Append(")); }");
        }

        source.AppendLine();
    }

    private static void WriteTypeOpening(StringBuilder source, string? @namespace, ImmutableArray<string> headers)
    {
        if (@namespace != null)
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
        ImmutableArray<string> Headers,
        string TypeName,
        string MemberName,
        bool IsCommand,
        ImmutableArray<string> Sources,
        Location? Location,
        DiagnosticDescriptor? Error,
        ImmutableArray<string> ErrorArguments)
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
                location,
                error,
                arguments.ToImmutableArray());
        }
    }
}
