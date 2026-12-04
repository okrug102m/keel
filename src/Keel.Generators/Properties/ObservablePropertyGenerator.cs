using System.Collections.Immutable;
using System.Text;
using Keel.Generators.Infrastructure;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Keel.Generators.Properties;

/// <summary>
/// Implements <c>[Observable]</c> members: a partial property gets a backing field and a setter that raises
/// the notifications, a field gets the property. The setter runs the changing hook, writes the value through
/// <c>SetProperty</c>, runs the changed hook, raises the dependent properties and notifies the commands.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class ObservablePropertyGenerator : IIncrementalGenerator
{
    private const string AttributeMetadataName = "Keel.Attributes.ObservableAttribute";
    private const string NotifiesMetadataName = "Keel.Attributes.NotifiesAttribute";
    private const string CommandMetadataName = "Keel.Attributes.CommandAttribute";
    private const string CompareWithMetadataName = "Keel.Attributes.CompareWithAttribute";
    private const string ValidationAttributeMetadataName = "System.ComponentModel.DataAnnotations.ValidationAttribute";
    private const string ValidatableMetadataName = "Keel.Abstractions.Models.IValidatable";

    private static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.FullyQualifiedFormat
        .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var models = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                AttributeMetadataName,
                static (node, _) => node is PropertyDeclarationSyntax or VariableDeclaratorSyntax,
                static (syntaxContext, _) => CreateModel(syntaxContext))
            .Where(static model => model is not null)
            .Collect();

        context.RegisterSourceOutput(models, static (productionContext, items) => Emit(productionContext, items!));
    }

    private static PropertyModel? CreateModel(GeneratorAttributeSyntaxContext context)
    {
        return context.TargetSymbol switch
        {
            IPropertySymbol property when context.TargetNode is PropertyDeclarationSyntax syntax => FromProperty(property, syntax),
            IFieldSymbol field when context.TargetNode is VariableDeclaratorSyntax syntax => FromField(field, syntax),
            _ => null,
        };
    }

    private static PropertyModel? FromProperty(IPropertySymbol property, PropertyDeclarationSyntax syntax)
    {
        var location = syntax.Identifier.GetLocation();
        var containingType = property.ContainingType;

        if (!TypeWriter.IsPartial(containingType))
        {
            return PropertyModel.Failed(Diagnostics.TypeMustBePartial, location, TypeWriter.DisplayName(containingType));
        }

        if (!TypeWriter.ValidateOwner(containingType, out var ownerError, out var ownerArguments))
        {
            return PropertyModel.Failed(ownerError!, location, ownerArguments);
        }

        if (!syntax.Modifiers.Any(SyntaxKind.PartialKeyword))
        {
            return PropertyModel.Failed(Diagnostics.PropertyMustBePartial, location, property.Name);
        }

        // The compiler would answer this with a raw CS8050: a partial property has no initializer, the value
        // lives in the field the generator creates anyway.
        if (syntax.Initializer is not null)
        {
            return PropertyModel.Failed(
              Diagnostics.PartialPropertyHasInitializer,
              location,
              property.Name,
              FieldNameFor(containingType, property.Name));
        }

        if (property.GetMethod is null || property.SetMethod is null)
        {
            return PropertyModel.Failed(Diagnostics.PropertyNeedsGetAndSet, location, property.Name);
        }

        if (property.SetMethod.IsInitOnly)
        {
            return PropertyModel.Failed(Diagnostics.InitSetterNotSupported, location, property.Name);
        }

        if (!TypeWriter.HasSetProperty(containingType))
        {
            return PropertyModel.Failed(Diagnostics.TypeHasNoSetProperty, location, TypeWriter.DisplayName(containingType));
        }

        return Model(containingType, property.Name, property.Type, FieldNameFor(containingType, property.Name), true, property.GetAttributes(), location);
    }

    private static PropertyModel? FromField(IFieldSymbol field, VariableDeclaratorSyntax syntax)
    {
        var location = syntax.Identifier.GetLocation();
        var containingType = field.ContainingType;

        if (!TypeWriter.IsPartial(containingType))
        {
            return PropertyModel.Failed(Diagnostics.TypeMustBePartial, location, TypeWriter.DisplayName(containingType));
        }

        if (!TypeWriter.ValidateOwner(containingType, out var ownerError, out var ownerArguments))
        {
            return PropertyModel.Failed(ownerError!, location, ownerArguments);
        }

        if (!TypeWriter.HasSetProperty(containingType))
        {
            return PropertyModel.Failed(Diagnostics.TypeHasNoSetProperty, location, TypeWriter.DisplayName(containingType));
        }

        if (field.IsReadOnly || field.IsConst || field.IsStatic || !field.DeclaredAccessibility.HasFlag(Accessibility.Private))
        {
            return PropertyModel.Failed(Diagnostics.FieldMustBePrivateInstance, location, field.Name);
        }

        // The Validator reads the validation attributes from the property, not the field: on a field they
        // silently do nothing, so this is better said right away.
        if (field.GetAttributes().Any(IsValidationAttribute))
        {
            return PropertyModel.Failed(
              Diagnostics.ValidationAttributeOnField,
              location,
              field.Name,
              PropertyNameFor(field.Name));
        }

        var propertyName = PropertyNameFor(field.Name);

        if (containingType.GetMembers(propertyName).Length > 0)
        {
            return PropertyModel.Failed(Diagnostics.FieldPropertyNameTaken, location, field.Name, propertyName);
        }

        return Model(containingType, propertyName, field.Type, field.Name, false, field.GetAttributes(), location);
    }

    private static PropertyModel Model(
      INamedTypeSymbol containingType,
      string propertyName,
      ITypeSymbol propertyType,
      string fieldName,
      bool declaresField,
      ImmutableArray<AttributeData> attributes,
      Location location)
    {
        List<string> changedFor = [];
        List<string> commands = [];

        foreach (var attribute in attributes)
        {
            if (attribute.AttributeClass?.ToDisplayString() == CompareWithMetadataName
              && attribute.ConstructorArguments.Length == 1
              && attribute.ConstructorArguments[0].Value is string other
              && !HasNotifiableMember(containingType, other))
            {
                return PropertyModel.Failed(Diagnostics.UnknownCompareTarget, location, other, TypeWriter.DisplayName(containingType));
            }

            if (attribute.AttributeClass?.ToDisplayString() != NotifiesMetadataName
              || attribute.ConstructorArguments.Length != 1
              || attribute.ConstructorArguments[0].Value is not string target)
            {
                continue;
            }

            // The name is resolved here, at compile time: the property gets PropertyChanged, the command gets
            // CanExecuteChanged, and a typo becomes a diagnostic instead of silence.
            if (HasNotifiableMember(containingType, target))
            {
                changedFor.Add(target);
            }
            else if (HasGeneratedCommand(containingType, target))
            {
                commands.Add(target);
            }
            else
            {
                return PropertyModel.Failed(
                  Diagnostics.UnknownNotifiesTarget,
                  location,
                  target,
                  TypeWriter.DisplayName(containingType));
            }
        }

        return new PropertyModel(
            Namespace: containingType.ContainingNamespace.IsGlobalNamespace
                ? null
                : containingType.ContainingNamespace.ToDisplayString(),
            Headers: TypeWriter.Headers(containingType),
            TypeName: TypeWriter.DisplayName(containingType),
            PropertyName: propertyName,
            PropertyType: propertyType.ToDisplayString(TypeFormat),
            FieldName: fieldName,
            DeclaresField: declaresField,
            Validates: Validates(containingType),
            ChangedFor: changedFor.ToImmutableArray(),
            Commands: commands.ToImmutableArray(),
            RevalidateFor: RevalidateFor(containingType, propertyName),
            Location: location,
            Error: null,
            ErrorArguments: ImmutableArray<string>.Empty);
    }

    /// <summary>
    /// A sealed type that does not implement <c>IValidatable</c> can never match the pattern the emitter would
    /// write, so the setter drops the validation call instead of failing to compile.
    /// </summary>
    private static bool Validates(INamedTypeSymbol containingType)
    {
        if (!containingType.IsSealed)
        {
            return true;
        }

        foreach (var implemented in containingType.AllInterfaces)
        {
            if (implemented.ToDisplayString() == ValidatableMetadataName)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// True when the name is a property of the type or its bases, including one the generator creates from
    /// an <c>[Observable]</c> field: that property does not exist in this compilation yet.
    /// </summary>
    private static bool HasNotifiableMember(INamedTypeSymbol type, string name)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.GetMembers(name)
              .OfType<IPropertySymbol>()
              .Any(member => TypeWriter.CanBeReferencedFrom(member, type)))
            {
                return true;
            }

            foreach (var field in current.GetMembers().OfType<IFieldSymbol>())
            {
                // The generated property is public even when the field is private in a base type.
                if (string.Equals(TypeWriter.PropertyNameFor(field.Name), name, StringComparison.Ordinal)
                  && field.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == AttributeMetadataName))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// True when the name is the command property a <c>[Command]</c> method generates.
    /// </summary>
    private static bool HasGeneratedCommand(INamedTypeSymbol type, string name)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            foreach (var method in current.GetMembers().OfType<IMethodSymbol>())
            {
                // The generated command property is public even when the method is private in a base type.
                if (string.Equals(TypeWriter.CommandNameFor(method.Name), name, StringComparison.Ordinal)
                  && method.GetAttributes().Any(attribute => attribute.AttributeClass?.ToDisplayString() == CommandMetadataName))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Members of the same type that have <c>[CompareWith(nameof(thisMember))]</c>: their error depends on
    /// this value, so the setter revalidates them.
    /// </summary>
    private static ImmutableArray<string> RevalidateFor(INamedTypeSymbol type, string propertyName)
    {
        List<string> dependents = [];

        foreach (var member in type.GetMembers())
        {
            var memberName = member switch
            {
                IPropertySymbol property => property.Name,
                IFieldSymbol field => PropertyNameFor(field.Name),
                _ => null,
            };

            if (memberName is null || string.Equals(memberName, propertyName, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var attribute in member.GetAttributes())
            {
                if (attribute.AttributeClass?.ToDisplayString() == CompareWithMetadataName
                  && attribute.ConstructorArguments.Length == 1
                  && attribute.ConstructorArguments[0].Value is string other
                  && string.Equals(other, propertyName, StringComparison.Ordinal))
                {
                    dependents.Add(memberName);
                    break;
                }
            }
        }

        return dependents.ToImmutableArray();
    }

    /// <summary>
    /// True when the attribute is a data annotation that validates a value, including
    /// <c>[CompareWith]</c>: such attributes belong to the generated property, not to the backing field.
    /// </summary>
    private static bool IsValidationAttribute(AttributeData attribute)
    {
        for (var type = attribute.AttributeClass; type is not null; type = type.BaseType)
        {
            if (type.ToDisplayString() == ValidationAttributeMetadataName)
            {
                return true;
            }
        }

        return false;
    }

    private static string FieldNameFor(INamedTypeSymbol type, string propertyName)
    {
        var candidate = char.ToLowerInvariant(propertyName[0]) + propertyName.Substring(1);

        while (type.GetMembers(candidate).Length > 0)
        {
            candidate = "_" + candidate;
        }

        return candidate;
    }

    private static string PropertyNameFor(string fieldName)
    {
        return TypeWriter.PropertyNameFor(fieldName);
    }

    private static void Emit(SourceProductionContext context, ImmutableArray<PropertyModel> models)
    {
        foreach (var model in models)
        {
            if (model.Error is not null)
            {
                context.ReportDiagnostic(Diagnostic.Create(model.Error, model.Location, model.ErrorArguments.ToArray()));
                continue;
            }

            var source = new StringBuilder();
            source.AppendLine("// <auto-generated/>");
            source.AppendLine("#nullable enable");
            source.AppendLine();
            WriteTypeOpening(source, model.Namespace, model.Headers);

            if (model.DeclaresField)
            {
                source.Append("    private ").Append(model.PropertyType).Append(' ').Append(model.FieldName).AppendLine(" = default!;");
                source.AppendLine();
            }

            // A property set is the hot path: the same event arguments can serve every notification.
            source.Append("    private static readonly global::System.ComponentModel.PropertyChangedEventArgs __")
                .Append(model.PropertyName).Append("Changed = new(nameof(").Append(model.PropertyName).AppendLine("));");
            source.Append("    private static readonly global::System.ComponentModel.PropertyChangingEventArgs __")
                .Append(model.PropertyName).Append("Changing = new(nameof(").Append(model.PropertyName).AppendLine("));");
            source.AppendLine();

            source.Append("    public ").Append(model.DeclaresField ? "partial " : string.Empty).Append(model.PropertyType).Append(' ').Append(model.PropertyName).AppendLine();
            source.AppendLine("    {");
            source.Append("        get => ").Append(model.FieldName).AppendLine(";");
            source.AppendLine("        set");
            source.AppendLine("        {");
            source.Append("            if (global::System.Collections.Generic.EqualityComparer<").Append(model.PropertyType)
                .Append(">.Default.Equals(").Append(model.FieldName).AppendLine(", value))");
            source.AppendLine("            {");
            source.AppendLine("                return;");
            source.AppendLine("            }");
            source.AppendLine();
            source.Append("            On").Append(model.PropertyName).AppendLine("Changing(value);");
            source.Append("            OnPropertyChanging(__").Append(model.PropertyName).AppendLine("Changing);");
            source.Append("            ").Append(model.FieldName).AppendLine(" = value;");
            source.Append("            OnPropertyChanged(__").Append(model.PropertyName).AppendLine("Changed);");
            source.Append("            On").Append(model.PropertyName).AppendLine("Changed(value);");
            source.AppendLine();
            if (model.Validates)
            {
                source.AppendLine("            if (this is global::Keel.Abstractions.Models.IValidatable validatable)");
                source.AppendLine("            {");
                source.Append("                validatable.ValidateProperty(").Append(model.PropertyName)
                    .Append(", nameof(").Append(model.PropertyName).AppendLine("));");

                foreach (var dependent in model.RevalidateFor)
                {
                    // The [CompareWith] pair is re-checked here: the source changes, so its error changes too.
                    source.Append("                validatable.ValidateProperty(").Append(dependent)
                        .Append(", nameof(").Append(dependent).AppendLine("));");
                }

                source.AppendLine("            }");
            }

            foreach (var changed in model.ChangedFor)
            {
                // Through the same counter as [DependsOn]: one dependency declared in two ways is
                // raised once.
                source.Append("            if (MarkDependentNotified(nameof(").Append(changed)
                  .Append("))) { OnPropertyChanged(nameof(").Append(changed).AppendLine(")); }");
            }

            foreach (var command in model.Commands)
            {
                source.Append("            if (MarkDependentNotified(nameof(").Append(command)
                  .Append("))) { ").Append(command).AppendLine(".NotifyCanExecuteChanged(); }");
            }

            source.AppendLine("        }");
            source.AppendLine("    }");
            source.AppendLine();
            source.Append("    partial void On").Append(model.PropertyName).Append("Changing(").Append(model.PropertyType).AppendLine(" value);");
            source.AppendLine();
            source.Append("    partial void On").Append(model.PropertyName).Append("Changed(").Append(model.PropertyType).AppendLine(" value);");
            WriteTypeClosing(source, model.Headers.Count);

            var hintName = model.TypeName.Replace('<', '_').Replace('>', '_') + "." + model.PropertyName + ".g.cs";
            context.AddSource(hintName, SourceText.From(source.ToString(), Encoding.UTF8));
        }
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
    /// Everything the emitter needs, or a diagnostic when the declaration is not supported.
    /// </summary>
    internal sealed record PropertyModel(
        string? Namespace,
        EquatableArray<string> Headers,
        string TypeName,
        string PropertyName,
        string PropertyType,
        string FieldName,
        bool DeclaresField,
        bool Validates,
        EquatableArray<string> ChangedFor,
        EquatableArray<string> Commands,
        EquatableArray<string> RevalidateFor,
        LocationRef Location,
        DiagnosticDescriptor? Error,
        EquatableArray<string> ErrorArguments)
    {
        public static PropertyModel Failed(DiagnosticDescriptor error, Location? location, params string[] arguments)
        {
            return new PropertyModel(
                null,
                ImmutableArray<string>.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                false,
                false,
                ImmutableArray<string>.Empty,
                ImmutableArray<string>.Empty,
                ImmutableArray<string>.Empty,
                location,
                error,
                arguments.ToImmutableArray());
        }
    }
}
