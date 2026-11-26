using System.Text;
using Keel.Generators.Infrastructure;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace Keel.Generators.Validation;

/// <summary>
/// Writes the validation plan of every view model of the assembly, so <c>ValidateAllProperties</c> reads the
/// annotated members through delegates instead of reflecting over the type.
/// </summary>
/// <remarks>
/// <para>
/// The plan is a list of <c>ValidationMember</c> values built at compile time; the generated partial class
/// overrides <c>ValidatableBase.ValidationMembers</c>, which is the only place the base class looks for it. A
/// type the generator cannot extend — one declared without <c>partial</c>, or one that writes the override
/// itself — keeps the reflected plan of the base class, so nothing breaks and nothing has to be opted into.
/// </para>
/// <para>
/// DataAnnotations itself still reflects over the attributes of the member when it validates it: the plan saves
/// the enumeration of the type, which happens on every validation of the whole form, not the attribute lookup.
/// </para>
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class ValidationPlanGenerator : IIncrementalGenerator
{
    private const string BaseTypeName = "Keel.Models.Validation.ValidatableBase";
    private const string ValidationAttributeName = "System.ComponentModel.DataAnnotations.ValidationAttribute";
    private const string PlanPropertyName = "ValidationMembers";
    private const string MemberType = "global::Keel.Models.Validation.ValidationMember";
    private const string PlanType =
      "global::System.Collections.Generic.IReadOnlyList<global::Keel.Models.Validation.ValidationMember>";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var plans = context.CompilationProvider.Select(static (compilation, _) => CreatePlans(compilation));

        context.RegisterSourceOutput(
          plans,
          static (productionContext, items) =>
          {
              foreach (var plan in items)
              {
                  productionContext.AddSource(plan.HintName, SourceText.From(Emit(plan), Encoding.UTF8));
              }
          });
    }

    private static EquatableArray<PlanModel> CreatePlans(Compilation compilation)
    {
        var baseType = compilation.GetTypeByMetadataName(BaseTypeName);
        var attributeType = compilation.GetTypeByMetadataName(ValidationAttributeName);

        if (baseType is null || attributeType is null)
        {
            return EquatableArray<PlanModel>.Empty;
        }

        List<PlanModel> plans = [];
        Collect(compilation.Assembly.GlobalNamespace, baseType, attributeType, plans);

        return EquatableArray.Create(plans.OrderBy(plan => plan.TypeName, StringComparer.Ordinal));
    }

    private static void Collect(
      INamespaceSymbol @namespace,
      INamedTypeSymbol baseType,
      INamedTypeSymbol attributeType,
      List<PlanModel> plans)
    {
        foreach (var member in @namespace.GetMembers())
        {
            switch (member)
            {
                case INamespaceSymbol nested:
                    Collect(nested, baseType, attributeType, plans);
                    break;
                case INamedTypeSymbol type:
                    Collect(type, baseType, attributeType, plans);
                    break;
            }
        }
    }

    private static void Collect(
      INamedTypeSymbol type,
      INamedTypeSymbol baseType,
      INamedTypeSymbol attributeType,
      List<PlanModel> plans)
    {
        foreach (var nested in type.GetTypeMembers())
        {
            Collect(nested, baseType, attributeType, plans);
        }

        if (!Derives(type, baseType) || !Partial(type))
        {
            return;
        }

        // An application that writes the override itself keeps it: a second declaration would not compile.
        if (type.GetMembers(PlanPropertyName).Length > 0)
        {
            return;
        }

        var members = AnnotatedMembers(type, baseType, attributeType);

        if (members.Count == 0)
        {
            return;
        }

        plans.Add(new PlanModel(
          Namespace: type.ContainingNamespace.IsGlobalNamespace ? null : type.ContainingNamespace.ToDisplayString(),
          Headers: TypeWriter.Headers(type),
          TypeName: TypeWriter.DisplayName(type),
          Members: members,
          HintName: type.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat)
            .Replace('<', '_')
            .Replace('>', '_') + ".ValidationPlan.g.cs"));
    }

    /// <summary>
    /// Public instance properties carrying a validation attribute, from the type down to, but not including,
    /// <c>ValidatableBase</c>; a member the derived type hides counts once, with the declaration that wins.
    /// </summary>
    /// <returns>
    /// The plan, or an empty array when an attribute cannot be written as code — the type then keeps the
    /// reflected plan instead of a plan that judges a value by some of its rules.
    /// </returns>
    private static EquatableArray<MemberModel> AnnotatedMembers(
      INamedTypeSymbol type,
      INamedTypeSymbol baseType,
      INamedTypeSymbol attributeType)
    {
        List<MemberModel> names = [];
        HashSet<string> seen = new(StringComparer.Ordinal);

        for (var current = type; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, baseType))
            {
                break;
            }

            foreach (var property in current.GetMembers().OfType<IPropertySymbol>())
            {
                if (property.IsStatic
                  || property.IsIndexer
                  || property.DeclaredAccessibility != Accessibility.Public
                  || !seen.Add(property.Name))
                {
                    continue;
                }

                var rules = new List<string>();
                var expressible = true;

                foreach (var attribute in property.GetAttributes())
                {
                    if (!Derives(attribute.AttributeClass, attributeType))
                    {
                        continue;
                    }

                    if (AttributeExpression(attribute) is { } expression)
                    {
                        rules.Add(expression);
                    }
                    else
                    {
                        expressible = false;
                        break;
                    }
                }

                if (!expressible)
                {
                    return EquatableArray<MemberModel>.Empty;
                }

                if (rules.Count > 0)
                {
                    names.Add(new MemberModel(property.Name, EquatableArray.Create(rules)));
                }
            }
        }

        return EquatableArray.Create(names);
    }

    /// <summary>
    /// Whether the type and every type around it are declared <c>partial</c>: a nested declaration inside a
    /// type that is not partial would not compile, so such a type keeps the reflected plan instead.
    /// </summary>
    private static bool Partial(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (!TypeWriter.IsPartial(current))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// The attribute as code — <c>new global::System.ComponentModel.DataAnnotations.RangeAttribute(1, 10)</c> —
    /// or <c>null</c> for a value the emitter cannot express.
    /// </summary>
    private static string? AttributeExpression(AttributeData attribute)
    {
        if (attribute.AttributeClass is not { } attributeClass)
        {
            return null;
        }

        List<string> arguments = [];

        foreach (var argument in attribute.ConstructorArguments)
        {
            if (Constant(argument) is not { } text)
            {
                return null;
            }

            arguments.Add(text);
        }

        var expression = new StringBuilder()
          .Append("new ")
          .Append(FullyQualified(attributeClass))
          .Append('(')
          .Append(string.Join(", ", arguments))
          .Append(')');

        if (attribute.NamedArguments.Length > 0)
        {
            List<string> named = [];

            foreach (var argument in attribute.NamedArguments)
            {
                if (Constant(argument.Value) is not { } text)
                {
                    return null;
                }

                named.Add(argument.Key + " = " + text);
            }

            expression.Append(" { ").Append(string.Join(", ", named)).Append(" }");
        }

        return expression.ToString();
    }

    private static string? Constant(TypedConstant constant)
    {
        switch (constant.Kind)
        {
            case TypedConstantKind.Primitive:
                return constant.Value is null
                  ? "null"
                  : SymbolDisplay.FormatPrimitive(constant.Value, quoteStrings: true, useHexadecimalNumbers: false);

            case TypedConstantKind.Enum:
                return constant.Type is null || constant.Value is null
                  ? null
                  : "(" + FullyQualified(constant.Type) + ")"
                    + SymbolDisplay.FormatPrimitive(constant.Value, quoteStrings: true, useHexadecimalNumbers: false);

            case TypedConstantKind.Type:
                return constant.Value is ITypeSymbol type ? "typeof(" + FullyQualified(type) + ")" : null;

            case TypedConstantKind.Array:
                List<string> items = [];

                foreach (var item in constant.Values)
                {
                    if (Constant(item) is not { } text || constant.Type is null)
                    {
                        return null;
                    }

                    items.Add(text);
                }

                return constant.Type is null
                  ? null
                  : "new " + FullyQualified(constant.Type) + " { " + string.Join(", ", items) + " }";

            default:
                return null;
        }
    }

    private static string FullyQualified(ITypeSymbol type) =>
      type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    private static bool Derives(INamedTypeSymbol? type, INamedTypeSymbol baseType)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, baseType))
            {
                return true;
            }
        }

        return false;
    }

    private static string Emit(PlanModel plan)
    {
        var source = new StringBuilder();

        source.AppendLine("// <auto-generated/>");
        source.AppendLine("#nullable enable");
        source.AppendLine();

        if (plan.Namespace is not null)
        {
            source.Append("namespace ").Append(plan.Namespace).AppendLine(";");
            source.AppendLine();
        }

        foreach (var header in plan.Headers)
        {
            source.Append(header).AppendLine();
            source.AppendLine("{");
        }

        source.Append("    private static readonly ").Append(MemberType).AppendLine("[] _validationMembers =");
        source.AppendLine("    [");

        foreach (var member in plan.Members)
        {
            source.Append("        new(\"").Append(member.Name).Append("\", static owner => ((")
              .Append(plan.TypeName).Append(")owner).").Append(member.Name).Append(", [")
              .Append(string.Join(", ", member.Rules))
              .AppendLine("]),");
        }

        source.AppendLine("    ];");
        source.AppendLine();
        source.AppendLine("    /// <inheritdoc />");
        source.Append("    protected override ").Append(PlanType).Append(' ').Append(PlanPropertyName).AppendLine();
        source.AppendLine("      => _validationMembers;");

        for (var index = 0; index < plan.Headers.Count; index++)
        {
            source.AppendLine("}");
        }

        return source.ToString();
    }

    /// <summary>One validated member and the code that judges it.</summary>
    internal sealed record MemberModel(string Name, EquatableArray<string> Rules);

    /// <summary>Everything the emitter needs for one type.</summary>
    internal sealed record PlanModel(
      string? Namespace,
      EquatableArray<string> Headers,
      string TypeName,
      EquatableArray<MemberModel> Members,
      string HintName);
}
