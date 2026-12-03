using System.Collections.Immutable;
using Keel.Generators.Infrastructure;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Keel.Generators.Registration;

/// <summary>
/// Checks the literal key of <c>IKeelModuleBuilder.Screen("...")</c> and <c>Fragment("...")</c> against the
/// keyed pairs of the assembly. A non-literal key is checked when the container starts.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ModuleKeyAnalyzer : DiagnosticAnalyzer
{
    private const string BuilderName = "Keel.Abstractions.Modules.IKeelModuleBuilder";
    private const string ViewModelName = "Keel.Abstractions.Models.IViewModel";
    private const string FragmentName = "Keel.Abstractions.Models.IFragment";

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
      [Diagnostics.ModuleKeyIsMissing, Diagnostics.ModuleKeyHasWrongRole];

    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterCompilationStartAction(start =>
        {
            var pairs = CollectPairs(start.Compilation);

            start.RegisterSyntaxNodeAction(
              node => Analyze(node, pairs),
              SyntaxKind.InvocationExpression);
        });
    }

    private static void Analyze(SyntaxNodeAnalysisContext context, IReadOnlyDictionary<string, KeyedPair> pairs)
    {
        if (context.Node is not InvocationExpressionSyntax invocation
          || invocation.ArgumentList.Arguments.Count != 1)
        {
            return;
        }

        var method = context.SemanticModel.GetSymbolInfo(invocation, context.CancellationToken).Symbol as IMethodSymbol;

        if (method?.ContainingType?.ToDisplayString() != BuilderName
          || method.Name is not ("Screen" or "Fragment"))
        {
            return;
        }

        var argument = invocation.ArgumentList.Arguments[0].Expression;
        var constant = context.SemanticModel.GetConstantValue(argument, context.CancellationToken);

        if (!constant.HasValue || constant.Value is not string key)
        {
            return;
        }

        var expected = method.Name == "Screen" ? ViewModelName : FragmentName;
        var role = method.Name == "Screen" ? "screen" : "fragment";

        if (!pairs.TryGetValue(key, out var pair))
        {
            context.ReportDiagnostic(Diagnostic.Create(Diagnostics.ModuleKeyIsMissing, argument.GetLocation(), key));

            return;
        }

        if (!pair.Implements(expected))
        {
            context.ReportDiagnostic(Diagnostic.Create(
              Diagnostics.ModuleKeyHasWrongRole,
              argument.GetLocation(),
              key,
              pair.TypeName,
              role));
        }
    }

    private static Dictionary<string, KeyedPair> CollectPairs(Compilation compilation)
    {
        var attributeType = compilation.GetTypeByMetadataName("Keel.Attributes.ViewAttribute");
        var pairs = new Dictionary<string, KeyedPair>(StringComparer.Ordinal);

        if (attributeType is null)
        {
            return pairs;
        }

        AddTypes(compilation.GlobalNamespace, attributeType, pairs);

        return pairs;
    }

    private static void AddTypes(
      INamespaceOrTypeSymbol container,
      INamedTypeSymbol attributeType,
      Dictionary<string, KeyedPair> pairs)
    {
        foreach (var member in container.GetMembers())
        {
            if (member is not INamespaceOrTypeSymbol child)
            {
                continue;
            }

            if (member is INamedTypeSymbol type)
            {
                foreach (var attribute in type.GetAttributes())
                {
                    if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, attributeType))
                    {
                        continue;
                    }

                    var key = attribute.NamedArguments
                      .Where(argument => argument.Key == "Key")
                      .Select(argument => argument.Value.Value as string)
                      .FirstOrDefault();

                    if (!string.IsNullOrWhiteSpace(key) && !pairs.ContainsKey(key!))
                    {
                        pairs.Add(key!, new KeyedPair(type));
                    }
                }
            }

            AddTypes(child, attributeType, pairs);
        }
    }

    private sealed class KeyedPair(INamedTypeSymbol type)
    {
        public string TypeName => type.ToDisplayString();

        public bool Implements(string interfaceName) =>
          type.AllInterfaces.Any(candidate =>
            candidate.ToDisplayString() == interfaceName
            || candidate.OriginalDefinition.ToDisplayString() == interfaceName);
    }
}
