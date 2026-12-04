using System.Collections.Immutable;
using System.Text;
using Keel.Generators.Infrastructure;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Keel.Avalonia.Generators.Properties;

/// <summary>
/// Generates Avalonia properties from partial members: <c>[StyledProperty]</c>, <c>[DirectProperty]</c> and
/// <c>[AttachedProperty]</c>. The output is the code a hand written control would contain, so nothing is
/// reflected over at runtime.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class PropertyGenerator : IIncrementalGenerator
{
    internal const string StyledAttribute = "Keel.Attributes.StyledPropertyAttribute";

    internal const string DirectAttribute = "Keel.Attributes.DirectPropertyAttribute";

    internal const string AttachedAttribute = "Keel.Attributes.AttachedPropertyAttribute";

    private static readonly DiagnosticDescriptor NeedsPartial = new(
      id: "KEEL200",
      title: "Property generator needs a partial type",
      messageFormat: "'{0}' must be declared partial to receive the generated property",
      category: "Keel.Avalonia",
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor UnsupportedOwner = new(
      id: "KEEL202",
      title: "Property generator supports plain classes only",
      messageFormat: "'{0}' must be a non-generic class: the generated part is written as a partial class",
      category: "Keel.Avalonia",
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor NestedOwner = new(
      id: "KEEL203",
      title: "Property generator supports top-level owners only",
      messageFormat: "'{0}' is nested in '{1}': move the control to the top level, the generated part is written as a top-level partial class",
      category: "Keel.Avalonia",
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor PropertyMustBePartial = new(
      id: "KEEL204",
      title: "The property must be partial",
      messageFormat: "Property '{0}' must be declared as 'public partial T Name {{ get; set; }}' to receive a generated Avalonia property",
      category: "Keel.Avalonia",
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

    private const string DefaultHost = "global::Avalonia.Controls.Control";

    private static readonly DiagnosticDescriptor SetterRequired = new(
      id: "KEEL205",
      title: "The Avalonia property must have a settable setter",
      messageFormat: "Property '{0}' must have a 'set' accessor: the generated Avalonia property writes it",
      category: "Keel.Avalonia",
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor AttachedMethodMustBePartial = new(
      id: "KEEL206",
      title: "The attached property accessor must be partial",
      messageFormat: "Method '{0}' must be declared partial to receive the generated attached property",
      category: "Keel.Avalonia",
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor BadDefault = new(
      id: "KEEL201",
      title: "Default value cannot be written in generated code",
      messageFormat: "The default value of '{0}' cannot be written as C#: {1}",
      category: "Keel.Avalonia",
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var styled = context.SyntaxProvider
          .ForAttributeWithMetadataName(StyledAttribute, IsProperty, (ctx, _) => Model(ctx, Kind.Styled))
          .SelectMany(static (models, _) => models);

        var direct = context.SyntaxProvider
          .ForAttributeWithMetadataName(DirectAttribute, IsProperty, (ctx, _) => Model(ctx, Kind.Direct))
          .SelectMany(static (models, _) => models);

        var attached = context.SyntaxProvider
          .ForAttributeWithMetadataName(AttachedAttribute, IsMethod, (ctx, _) => Model(ctx, Kind.Attached))
          .SelectMany(static (models, _) => models);

        var all = styled.Collect().Combine(direct.Collect()).Combine(attached.Collect());

        context.RegisterSourceOutput(all, static (output, tuple) =>
        {
            var ((styledModels, directModels), attachedModels) = tuple;

            Emit(output, styledModels.AddRange(directModels).AddRange(attachedModels));
        });
    }

    private static bool IsProperty(SyntaxNode node, CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        return node is PropertyDeclarationSyntax;
    }

    private static bool IsMethod(SyntaxNode node, CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        return node is MethodDeclarationSyntax;
    }

    private static ImmutableArray<PropertyModel> Model(GeneratorAttributeSyntaxContext context, Kind kind)
    {
        var attribute = context.Attributes[0];
        var symbol = context.TargetSymbol;
        var owner = symbol.ContainingType;
        var location = symbol.Locations.FirstOrDefault();

        if (owner is null)
        {
            return [];
        }

        if (owner.ContainingType is not null)
        {
            return [PropertyModel.Failed(NestedOwner, location, owner.Name, owner.ContainingType.Name)];
        }

        if (!IsPartial(owner))
        {
            return [PropertyModel.Failed(NeedsPartial, location, owner.Name)];
        }

        // A struct, a record or a generic owner would need a different declaration: without the check the
        // generator writes "partial class" and the application stops compiling without a word about why.
        if (owner.TypeKind != TypeKind.Class || owner.IsRecord || owner.TypeParameters.Length > 0)
        {
            return [PropertyModel.Failed(UnsupportedOwner, location, owner.Name)];
        }

        var defaults = attribute.NamedArguments
          .ToImmutableDictionary(argument => argument.Key, argument => argument.Value);

        var inherits = Flag(defaults, "Inherits");
        var changed = Text(defaults, "Changed");

        if (kind == Kind.Attached)
        {
            if (context.TargetNode is not MethodDeclarationSyntax methodSyntax
              || !methodSyntax.Modifiers.Any(SyntaxKind.PartialKeyword))
            {
                return [PropertyModel.Failed(AttachedMethodMustBePartial, location, symbol.Name)];
            }

            return [Attached(symbol, owner, defaults, inherits, changed, location)];
        }

        if (context.TargetNode is not PropertyDeclarationSyntax propertySyntax
          || !propertySyntax.Modifiers.Any(SyntaxKind.PartialKeyword))
        {
            return [PropertyModel.Failed(PropertyMustBePartial, location, symbol.Name)];
        }

        var property = (IPropertySymbol)symbol;

        if (property.SetMethod is null || property.SetMethod.IsInitOnly)
        {
            return [PropertyModel.Failed(SetterRequired, location, property.Name)];
        }

        var type = property.Type.ToDisplayString(Formats.FullyQualified);

        return kind == Kind.Styled
          ? [Styled(property, owner, type, defaults, inherits, changed, Flag(defaults, "AffectsRender"), Flag(defaults, "AffectsMeasure"), location)]
          : [Direct(property, owner, type, changed, location)];
    }

    private static PropertyModel Styled(
      IPropertySymbol property,
      INamedTypeSymbol owner,
      string type,
      ImmutableDictionary<string, TypedConstant> defaults,
      bool inherits,
      string? changed,
      bool affectsRender,
      bool affectsMeasure,
      Location? location)
    {
        var model = Base(property, owner, type, location) with
        {
            Kind = Kind.Styled,
            Inherits = inherits,
            Changed = changed,
            Coerce = Text(defaults, "Coerce"),
            AffectsRender = affectsRender,
            AffectsMeasure = affectsMeasure,
        };

        if (TryDefault(defaults, type, property.Type, out var literal, out var error))
        {
            return model with { DefaultLiteral = literal };
        }

        return model with
        {
            Error = BadDefault,
            ErrorArguments = EquatableArray.Create(new object[] { property.Name, error ?? "unknown" }),
        };
    }

    private static PropertyModel Direct(IPropertySymbol property, INamedTypeSymbol owner, string type, string? changed, Location? location)
    {
        var fieldInitializer = property.Type.IsReferenceType && property.Type.NullableAnnotation != NullableAnnotation.Annotated
          ? " = default!"
          : string.Empty;

        return Base(property, owner, type, location) with
        {
            Kind = Kind.Direct,
            Changed = changed,
            FieldInitializer = fieldInitializer,
        };
    }

    private static PropertyModel Attached(
      ISymbol symbol,
      INamedTypeSymbol owner,
      ImmutableDictionary<string, TypedConstant> defaults,
      bool inherits,
      string? changed,
      Location? location)
    {
        var method = (IMethodSymbol)symbol;
        var name = method.Name.StartsWith("Get", StringComparison.Ordinal) && method.Name.Length > 3
          ? method.Name.Substring(3)
          : method.Name;
        var type = method.ReturnType.ToDisplayString(Formats.FullyQualified);

        if (!TryDefault(defaults, type, method.ReturnType, out var literal, out var error))
        {
            return PropertyModel.Failed(BadDefault, location, name, error ?? "unknown");
        }

        return new PropertyModel
        {
            Kind = Kind.Attached,
            Namespace = Namespace(owner),
            OwnerName = owner.Name,
            PropertyName = name,
            PropertyType = type,
            DefaultLiteral = literal,
            Inherits = inherits,
            Changed = changed,
            HostType = HostType(defaults),
            Accessibility = AccessibilityOf(method),
            Location = location,
        };
    }

    private static PropertyModel Base(IPropertySymbol property, INamedTypeSymbol owner, string type, Location? location)
    {
        return new PropertyModel
        {
            Namespace = Namespace(owner),
            OwnerName = owner.Name,
            PropertyName = property.Name,
            PropertyType = type,
            FieldName = FieldNameFor(owner, property.Name),
            Accessibility = AccessibilityOf(property),
            Location = location,
        };
    }

    private static void Emit(SourceProductionContext context, ImmutableArray<PropertyModel> models)
    {
        foreach (var broken in models.Where(model => model.Error is not null))
        {
            context.ReportDiagnostic(Diagnostic.Create(broken.Error!, broken.Location, broken.ErrorArguments.ToArray()));
        }

        var groups = models
          .Where(model => model.Error is null)
          .GroupBy(model => (model.Namespace, model.OwnerName));

        foreach (var group in groups)
        {
            var source = new StringBuilder();
            source.AppendLine("// <auto-generated/>");
            source.AppendLine("#nullable enable");
            source.AppendLine();

            if (group.Key.Namespace is { Length: > 0 } @namespace)
            {
                source.Append("namespace ").Append(@namespace).AppendLine(";");
                source.AppendLine();
            }

            source.Append("partial class ").Append(group.Key.OwnerName).AppendLine();
            source.AppendLine("{");

            List<string> hooks = [];

            foreach (var model in group)
            {
                WriteMember(source, model, hooks);
            }

            if (hooks.Count > 0)
            {
                source.Append("    static ").Append(group.Key.OwnerName).AppendLine("()");
                source.AppendLine("    {");

                foreach (var hook in hooks)
                {
                    source.Append("        ").AppendLine(hook);
                }

                source.AppendLine("    }");
            }

            source.AppendLine("}");

            var hint = (group.Key.Namespace is { Length: > 0 } ns ? ns + "." : string.Empty)
              + group.Key.OwnerName + ".Properties.g.cs";

            context.AddSource(hint, SourceText.From(source.ToString(), Encoding.UTF8));
        }
    }

    private static void WriteMember(StringBuilder source, PropertyModel model, List<string> hooks)
    {
        var owner = model.OwnerName;
        var name = model.PropertyName;
        var type = model.PropertyType;

        switch (model.Kind)
        {
            case Kind.Styled:
                source.Append("    public static readonly global::Avalonia.StyledProperty<").Append(type)
                  .Append("> ").Append(name).AppendLine("Property =");
                source.Append("        global::Avalonia.AvaloniaProperty.Register<").Append(owner)
                  .Append(", ").Append(type).AppendLine(">(");
                source.Append("            nameof(").Append(name).AppendLine("),");
                source.Append("            defaultValue: ").Append(model.DefaultLiteral).AppendLine(",");
                source.Append("            inherits: ").Append(model.Inherits ? "true" : "false")
                  .Append(model.Coerce is { Length: > 0 } coerce ? ", coerce: " + coerce : string.Empty)
                  .AppendLine(");");
                source.AppendLine();
                source.Append("    ").Append(model.Accessibility).Append(" partial ").Append(type).Append(' ').Append(name).AppendLine();
                source.AppendLine("    {");
                source.Append("        get => GetValue(").Append(name).AppendLine("Property);");
                source.Append("        set => SetValue(").Append(name).AppendLine("Property, value);");
                source.AppendLine("    }");
                source.AppendLine();

                if (model.Changed is { Length: > 0 } changed)
                {
                    hooks.Add($"global::Avalonia.AvaloniaObjectExtensions.AddClassHandler<{owner}>(" +
            $"((global::Avalonia.AvaloniaProperty){name}Property).Changed, (control, args) => control.{changed}(args));");
                }

                if (model.AffectsRender)
                {
                    hooks.Add($"global::Avalonia.Visual.AffectsRender<{owner}>({name}Property);");
                }

                if (model.AffectsMeasure)
                {
                    hooks.Add($"global::Avalonia.Layout.Layoutable.AffectsMeasure<{owner}>({name}Property);");
                }

                break;

            case Kind.Direct:
                source.Append("    public static readonly global::Avalonia.DirectProperty<").Append(owner)
                  .Append(", ").Append(type).Append("> ").Append(name).AppendLine("Property =");
                source.Append("        global::Avalonia.AvaloniaProperty.RegisterDirect<").Append(owner)
                  .Append(", ").Append(type).AppendLine(">(");
                source.Append("            nameof(").Append(name).AppendLine("),");
                source.Append("            static control => control.").Append(name).AppendLine(",");
                source.Append("            static (control, value) => control.").Append(name).AppendLine(" = value);");
                source.AppendLine();
                source.Append("    private ").Append(type).Append(' ').Append(model.FieldName)
                  .Append(model.FieldInitializer).AppendLine(";");
                source.AppendLine();
                source.Append("    ").Append(model.Accessibility).Append(" partial ").Append(type).Append(' ').Append(name).AppendLine();
                source.AppendLine("    {");
                source.Append("        get => ").Append(model.FieldName).AppendLine(";");
                source.Append("        set => SetAndRaise(").Append(name).Append("Property, ref ")
                  .Append(model.FieldName).AppendLine(", value);");
                source.AppendLine("    }");
                source.AppendLine();

                if (model.Changed is { Length: > 0 } directChanged)
                {
                    hooks.Add($"global::Avalonia.AvaloniaObjectExtensions.AddClassHandler<{owner}>(" +
            $"((global::Avalonia.AvaloniaProperty){name}Property).Changed, (control, args) => control.{directChanged}(args));");
                }

                break;

            case Kind.Attached:
                source.Append("    public static readonly global::Avalonia.AttachedProperty<").Append(type)
                  .Append("> ").Append(name).AppendLine("Property =");
                source.Append("        global::Avalonia.AvaloniaProperty.RegisterAttached<")
                  .Append("global::Avalonia.Controls.Control, ").Append(model.HostType).Append(", ")
                  .Append(type).AppendLine(">(");
                source.Append("            \"").Append(name).AppendLine("\",");
                source.Append("            defaultValue: ").Append(model.DefaultLiteral).AppendLine(",");
                source.Append("            inherits: ").Append(model.Inherits ? "true" : "false").AppendLine(");");
                source.AppendLine();
                source.Append("    ").Append(model.Accessibility).Append(" static partial ").Append(type).Append(" Get").Append(name)
                  .AppendLine("(global::Avalonia.AvaloniaObject target)");
                source.AppendLine("    {");
                source.Append("        return target.GetValue(").Append(name).AppendLine("Property);");
                source.AppendLine("    }");
                source.AppendLine();
                source.Append("    ").Append(model.Accessibility).Append(" static void Set").Append(name)
                  .Append("(global::Avalonia.AvaloniaObject target, ").Append(type).AppendLine(" value)");
                source.AppendLine("    {");
                source.Append("        target.SetValue(").Append(name).AppendLine("Property, value);");
                source.AppendLine("    }");
                source.AppendLine();

                if (model.Changed is { Length: > 0 } attachedChanged)
                {
                    hooks.Add($"global::Avalonia.AvaloniaObjectExtensions.AddClassHandler<{model.HostType}>(" +
            $"((global::Avalonia.AvaloniaProperty){name}Property).Changed, (control, args) => {attachedChanged}(control, args));");
                }

                break;
        }
    }

    private static bool TryDefault(
      ImmutableDictionary<string, TypedConstant> defaults,
      string propertyType,
      ITypeSymbol target,
      out string literal,
      out string? error)
    {
        error = null;

        if (!defaults.TryGetValue("DefaultValue", out var constant))
        {
            literal = "default(" + propertyType + ")";

            return true;
        }

        if (constant.IsNull)
        {
            if (target.IsValueType && target.NullableAnnotation != NullableAnnotation.Annotated
              && target.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T)
            {
                literal = "default(" + propertyType + ")";
                error = "an explicit null is not a value of " + propertyType;

                return false;
            }

            literal = "null";

            return true;
        }

        literal = constant.ToCSharpString();

        if (string.IsNullOrWhiteSpace(literal))
        {
            error = "the constant has no C# form";
            literal = "default(" + propertyType + ")";

            return false;
        }

        if (target.TypeKind == TypeKind.Enum)
        {
            var member = target.GetMembers()
              .OfType<IFieldSymbol>()
              .FirstOrDefault(field => Equals(field.ConstantValue, constant.Value));

            if (member is not null)
            {
                literal = target.ToDisplayString(Formats.FullyQualified) + "." + member.Name;

                return true;
            }
        }

        literal = target.SpecialType switch
        {
            SpecialType.System_Single => literal + "f",
            SpecialType.System_Decimal => literal + "m",
            SpecialType.System_Int64 => literal + "L",
            SpecialType.System_UInt64 => literal + "UL",
            SpecialType.System_Int16 => "(short)(" + literal + ")",
            SpecialType.System_UInt16 => "(ushort)(" + literal + ")",
            SpecialType.System_Byte => "(byte)(" + literal + ")",
            SpecialType.System_SByte => "(sbyte)(" + literal + ")",
            _ => literal,
        };

        return true;
    }

    private static string AccessibilityOf(ISymbol symbol) => symbol.DeclaredAccessibility switch
    {
        Accessibility.Public => "public",
        Accessibility.Private => "private",
        Accessibility.Protected => "protected",
        Accessibility.ProtectedOrInternal => "protected internal",
        Accessibility.ProtectedAndInternal => "private protected",
        _ => "internal",
    };

    private static string FieldNameFor(INamedTypeSymbol owner, string propertyName)
    {
        var candidate = "_" + char.ToLowerInvariant(propertyName[0]) + propertyName.Substring(1);

        while (owner.GetMembers(candidate).Length > 0)
        {
            candidate = "_" + candidate;
        }

        return candidate;
    }

    private static bool IsPartial(INamedTypeSymbol type)
    {
        return type.DeclaringSyntaxReferences
          .Select(reference => reference.GetSyntax())
          .OfType<TypeDeclarationSyntax>()
          .Any(declaration => declaration.Modifiers.Any(SyntaxKind.PartialKeyword));
    }

    private static string Namespace(INamedTypeSymbol type)
    {
        return type.ContainingNamespace.IsGlobalNamespace
          ? string.Empty
          : type.ContainingNamespace.ToDisplayString();
    }

    private static bool Flag(ImmutableDictionary<string, TypedConstant> values, string name)
    {
        return values.TryGetValue(name, out var value) && value.Value is true;
    }

    private static string HostType(ImmutableDictionary<string, TypedConstant> values)
    {
        return values.TryGetValue("Host", out var value) && value.Value is INamedTypeSymbol host
          ? host.ToDisplayString(Formats.FullyQualified)
          : DefaultHost;
    }

    private static string? Text(ImmutableDictionary<string, TypedConstant> values, string name)
    {
        return values.TryGetValue(name, out var value) && value.Value is string text && text.Length > 0 ? text : null;
    }

    private enum Kind
    {
        Styled,
        Direct,
        Attached,
    }

    private sealed record PropertyModel
    {
        public Kind Kind { get; init; }

        public string Namespace { get; init; } = string.Empty;

        public string OwnerName { get; init; } = string.Empty;

        public string PropertyName { get; init; } = string.Empty;

        public string PropertyType { get; init; } = string.Empty;

        public string FieldName { get; init; } = string.Empty;

        public string Accessibility { get; init; } = "public";

        public string FieldInitializer { get; init; } = string.Empty;

        public string DefaultLiteral { get; init; } = string.Empty;

        public bool Inherits { get; init; }

        public string? Changed { get; init; }

        public string? Coerce { get; init; }

        public string HostType { get; init; } = DefaultHost;

        public bool AffectsRender { get; init; }

        public bool AffectsMeasure { get; init; }

        public LocationRef Location { get; init; }

        public DiagnosticDescriptor? Error { get; init; }

        public EquatableArray<object> ErrorArguments { get; init; }

        public static PropertyModel Failed(DiagnosticDescriptor error, Location? location, params object[] arguments)
        {
            return new PropertyModel { Error = error, Location = location, ErrorArguments = EquatableArray.Create(arguments) };
        }
    }

    private static class Formats
    {
        public static readonly SymbolDisplayFormat FullyQualified =
          SymbolDisplayFormat.FullyQualifiedFormat
            .WithMiscellaneousOptions(
              SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier
              | SymbolDisplayMiscellaneousOptions.UseSpecialTypes);
    }
}
