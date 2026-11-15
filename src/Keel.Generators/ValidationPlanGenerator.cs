using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Keel.Generators;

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
    private const string BaseTypeName = "Keel.Models.ValidatableBase";
    private const string ValidationAttributeName = "System.ComponentModel.DataAnnotations.ValidationAttribute";
    private const string PlanPropertyName = "ValidationMembers";
    private const string MemberType = "global::Keel.Models.ValidationMember";
    private const string PlanType =
      "global::System.Collections.Generic.IReadOnlyList<global::Keel.Models.ValidationMember>";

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

    private static ImmutableArray<PlanModel> CreatePlans(Compilation compilation)
    {
        var baseType = compilation.GetTypeByMetadataName(BaseTypeName);
        var attributeType = compilation.GetTypeByMetadataName(ValidationAttributeName);

        if (baseType is null || attributeType is null)
        {
            return ImmutableArray<PlanModel>.Empty;
        }

        List<PlanModel> plans = [];
        Collect(compilation.Assembly.GlobalNamespace, baseType, attributeType, plans);

        return plans.OrderBy(plan => plan.TypeName, StringComparer.Ordinal).ToImmutableArray();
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

        if (members.IsEmpty)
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
    private static ImmutableArray<string> AnnotatedMembers(
      INamedTypeSymbol type,
      INamedTypeSymbol baseType,
      INamedTypeSymbol attributeType)
    {
        List<string> names = [];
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

                if (property.GetAttributes().Any(attribute => Derives(attribute.AttributeClass, attributeType)))
                {
                    names.Add(property.Name);
                }
            }
        }

        return [.. names];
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
            source.Append("        new(\"").Append(member).Append("\", static owner => ((")
              .Append(plan.TypeName).Append(")owner).").Append(member).AppendLine("),");
        }

        source.AppendLine("    ];");
        source.AppendLine();
        source.AppendLine("    /// <inheritdoc />");
        source.Append("    protected override ").Append(PlanType).Append(' ').Append(PlanPropertyName).AppendLine();
        source.AppendLine("      => _validationMembers;");

        for (var index = 0; index < plan.Headers.Length; index++)
        {
            source.AppendLine("}");
        }

        return source.ToString();
    }

    /// <summary>Everything the emitter needs for one type.</summary>
    internal sealed record PlanModel(
      string? Namespace,
      ImmutableArray<string> Headers,
      string TypeName,
      ImmutableArray<string> Members,
      string HintName);
}
