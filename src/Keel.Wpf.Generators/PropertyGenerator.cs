using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Keel.Wpf.Generators;

/// <summary>
/// Generates WPF dependency properties from partial members: <c>[DependencyProperty]</c> on a property and
/// <c>[AttachedProperty]</c> on a <c>GetXxx</c> method. The output is what a hand written control contains,
/// so nothing is reflected over at runtime.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class PropertyGenerator : IIncrementalGenerator
{
    internal const string DependencyAttribute = "Keel.Attributes.DependencyPropertyAttribute";

    internal const string AttachedAttribute = "Keel.Attributes.AttachedPropertyAttribute";

    private static readonly DiagnosticDescriptor NeedsPartial = new(
      id: "KEEL300",
      title: "Property generator needs a partial type",
      messageFormat: "'{0}' must be declared partial to receive the generated property",
      category: "Keel.Wpf",
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

    private static readonly DiagnosticDescriptor BadDefault = new(
      id: "KEEL301",
      title: "Default value cannot be written in generated code",
      messageFormat: "The default value of '{0}' cannot be written as C#: {1}",
      category: "Keel.Wpf",
      defaultSeverity: DiagnosticSeverity.Error,
      isEnabledByDefault: true);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var properties = context.SyntaxProvider
          .ForAttributeWithMetadataName(DependencyAttribute, IsProperty, (ctx, _) => Model(ctx, attached: false))
          .SelectMany(static (models, _) => models);

        var attached = context.SyntaxProvider
          .ForAttributeWithMetadataName(AttachedAttribute, IsMethod, (ctx, _) => Model(ctx, attached: true))
          .SelectMany(static (models, _) => models);

        context.RegisterSourceOutput(
          properties.Collect().Combine(attached.Collect()),
          static (output, pair) => Emit(output, pair.Left.AddRange(pair.Right)));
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

    private static ImmutableArray<PropertyModel> Model(GeneratorAttributeSyntaxContext context, bool attached)
    {
        var attribute = context.Attributes[0];
        var symbol = context.TargetSymbol;
        var owner = symbol.ContainingType;
        var location = symbol.Locations.FirstOrDefault();

        if (owner == null || owner.ContainingType != null)
        {
            return [];
        }

        if (!IsPartial(owner))
        {
            return [PropertyModel.Failed(NeedsPartial, location, owner.Name)];
        }

        var defaults = attribute.NamedArguments
          .Where(argument => !argument.Value.IsNull)
          .ToImmutableDictionary(argument => argument.Key, argument => argument.Value);

        var changed = Text(defaults, "Changed");
        var flags = Flags(defaults);

        if (attached)
        {
            return [Attached(symbol, owner, defaults, changed, flags, location)];
        }

        var property = (IPropertySymbol)symbol;
        var type = property.Type.ToDisplayString(Formats.FullyQualified);

        return TryDefault(defaults, type, out var literal, out var error)
          ? [new PropertyModel
          {
              IsAttached = false,
              Namespace = Namespace(owner),
              OwnerName = owner.Name,
              PropertyName = property.Name,
              PropertyType = type,
              DefaultLiteral = literal,
              Changed = changed,
              Coerce = Text(defaults, "Coerce"),
              Flags = flags,
              Location = location,
          }]
          : [PropertyModel.Failed(BadDefault, location, property.Name, error ?? "unknown")];
    }

    private static PropertyModel Attached(
      ISymbol symbol,
      INamedTypeSymbol owner,
      ImmutableDictionary<string, TypedConstant> defaults,
      string? changed,
      string flags,
      Location? location)
    {
        var method = (IMethodSymbol)symbol;
        var name = method.Name.StartsWith("Get", StringComparison.Ordinal) && method.Name.Length > 3
          ? method.Name.Substring(3)
          : method.Name;
        var type = method.ReturnType.ToDisplayString(Formats.FullyQualified);

        if (!TryDefault(defaults, type, out var literal, out var error))
        {
            return PropertyModel.Failed(BadDefault, location, name, error ?? "unknown");
        }

        return new PropertyModel
        {
            IsAttached = true,
            Namespace = Namespace(owner),
            OwnerName = owner.Name,
            PropertyName = name,
            PropertyType = type,
            DefaultLiteral = literal,
            Changed = changed,
            Flags = flags,
            Location = location,
        };
    }

    private static bool TryDefault(
      ImmutableDictionary<string, TypedConstant> defaults,
      string propertyType,
      out string literal,
      out string? error)
    {
        error = null;

        if (!defaults.TryGetValue("DefaultValue", out var constant) || constant.IsNull)
        {
            literal = "default(" + propertyType + ")";

            return true;
        }

        literal = constant.ToCSharpString();

        if (string.IsNullOrWhiteSpace(literal))
        {
            error = "the constant has no C# form";
            literal = "default(" + propertyType + ")";

            return false;
        }

        return true;
    }

    private static string Flags(ImmutableDictionary<string, TypedConstant> values)
    {
        var flags = new List<string>();

        if (Flag(values, "Inherits"))
        {
            flags.Add("Inherits");
        }

        if (Flag(values, "BindsTwoWayByDefault"))
        {
            flags.Add("BindsTwoWayByDefault");
        }

        if (Flag(values, "AffectsRender"))
        {
            flags.Add("AffectsRender");
        }

        if (Flag(values, "AffectsMeasure"))
        {
            flags.Add("AffectsMeasure");
        }

        return flags.Count == 0
          ? "global::System.Windows.FrameworkPropertyMetadataOptions.None"
          : "global::System.Windows.FrameworkPropertyMetadataOptions." + string.Join(" | global::System.Windows.FrameworkPropertyMetadataOptions.", flags);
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

    private static string? Text(ImmutableDictionary<string, TypedConstant> values, string name)
    {
        return values.TryGetValue(name, out var value) && value.Value is string text && text.Length > 0 ? text : null;
    }

    private static void Emit(SourceProductionContext context, ImmutableArray<PropertyModel> models)
    {
        foreach (var broken in models.Where(model => model.Error != null))
        {
            context.ReportDiagnostic(Diagnostic.Create(broken.Error!, broken.Location, broken.ErrorArguments.ToArray()));
        }

        var groups = models
          .Where(model => model.Error == null)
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

            foreach (var model in group)
            {
                WriteMember(source, model);
            }

            source.AppendLine("}");

            var hint = (group.Key.Namespace is { Length: > 0 } ns ? ns + "." : string.Empty)
              + group.Key.OwnerName + ".Properties.g.cs";

            context.AddSource(hint, SourceText.From(source.ToString(), Encoding.UTF8));
        }
    }

    private static void WriteMember(StringBuilder source, PropertyModel model)
    {
        var owner = model.OwnerName;
        var name = model.PropertyName;
        var type = model.PropertyType;

        source.Append("    public static readonly global::System.Windows.DependencyProperty ").Append(name).AppendLine("Property =");
        source.Append("        global::System.Windows.DependencyProperty.").Append(model.IsAttached ? "RegisterAttached(" : "Register(").AppendLine();
        source.Append("            ").Append(model.IsAttached ? "\"" + name + "\"" : "nameof(" + name + ")").AppendLine(",");
        source.Append("            typeof(").Append(type).AppendLine("),");
        source.Append("            typeof(").Append(owner).AppendLine("),");
        source.AppendLine("            new global::System.Windows.FrameworkPropertyMetadata(");
        source.Append("                defaultValue: ").Append(model.DefaultLiteral).AppendLine(",");
        source.Append("                flags: ").Append(model.Flags).AppendLine(",");
        source.Append("                propertyChangedCallback: ").Append(model.Changed ?? "null").AppendLine(",");
        source.Append("                coerceValueCallback: ").Append(model.Coerce ?? "null").AppendLine("));");
        source.AppendLine();

        if (model.IsAttached)
        {
            source.Append("    public static partial ").Append(type).Append(" Get").Append(name)
              .AppendLine("(global::System.Windows.DependencyObject target)");
            source.AppendLine("    {");
            source.Append("        return (").Append(type).Append(")target.GetValue(").Append(name).AppendLine("Property);");
            source.AppendLine("    }");
            source.AppendLine();
            source.Append("    public static void Set").Append(name)
              .Append("(global::System.Windows.DependencyObject target, ").Append(type).AppendLine(" value)");
            source.AppendLine("    {");
            source.Append("        target.SetValue(").Append(name).AppendLine("Property, value);");
            source.AppendLine("    }");
            source.AppendLine();

            return;
        }

        source.Append("    public partial ").Append(type).Append(' ').Append(name).AppendLine();
        source.AppendLine("    {");
        source.Append("        get => (").Append(type).Append(")GetValue(").Append(name).AppendLine("Property);");
        source.Append("        set => SetValue(").Append(name).AppendLine("Property, value);");
        source.AppendLine("    }");
        source.AppendLine();
    }

    private sealed record PropertyModel
    {
        public bool IsAttached { get; init; }

        public string Namespace { get; init; } = string.Empty;

        public string OwnerName { get; init; } = string.Empty;

        public string PropertyName { get; init; } = string.Empty;

        public string PropertyType { get; init; } = string.Empty;

        public string DefaultLiteral { get; init; } = string.Empty;

        public string? Changed { get; init; }

        public string? Coerce { get; init; }

        public string Flags { get; init; } = string.Empty;

        public Location? Location { get; init; }

        public DiagnosticDescriptor? Error { get; init; }

        public object[] ErrorArguments { get; init; } = [];

        public static PropertyModel Failed(DiagnosticDescriptor error, Location? location, params object[] arguments)
        {
            return new PropertyModel { Error = error, Location = location, ErrorArguments = arguments };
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
