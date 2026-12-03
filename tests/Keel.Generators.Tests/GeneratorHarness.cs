using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Keel.Generators.Tests;

/// <summary>
/// Runs the generators over a source string and, when a test needs it, compiles the result the way a
/// consumer with <c>TreatWarningsAsErrors</c> does.
/// </summary>
internal static class GeneratorHarness
{
    /// <summary>
    /// Text of a diagnostic in the invariant culture, which is what a test asserts on.
    /// </summary>
    public static string Message(Diagnostic diagnostic)
    {
        return diagnostic.GetMessage(CultureInfo.InvariantCulture);
    }

    public static string Generate(string source, params IIncrementalGenerator[] generators)
    {
        var driver = CSharpGeneratorDriver.Create(generators);
        var result = driver.RunGenerators(Compilation(source)).GetRunResult();

        return string.Join(
            "\n",
            result.Results
                .SelectMany(generated => generated.GeneratedSources)
                .Select(generated => generated.SourceText.ToString()));
    }

    public static ImmutableArray<Diagnostic> Analyze(string source, DiagnosticAnalyzer analyzer)
    {
        var compilation = Compilation(Parse(source));

        return compilation.WithAnalyzers(ImmutableArray.Create(analyzer)).GetAnalyzerDiagnosticsAsync().GetAwaiter().GetResult();
    }

    public static ImmutableArray<Diagnostic> Run(string source, params IIncrementalGenerator[] generators)
    {
        var driver = CSharpGeneratorDriver.Create(generators);

        return driver.RunGenerators(Compilation(source)).GetRunResult().Diagnostics;
    }

    /// <summary>
    /// Diagnostics of the compilation with the generated sources added: any warning would be a build error
    /// for a consumer that turns warnings into errors.
    /// </summary>
    public static ImmutableArray<Diagnostic> Compile(string source, params IIncrementalGenerator[] generators)
    {
        var driver = CSharpGeneratorDriver.Create(generators);
        var run = driver.RunGeneratorsAndUpdateCompilation(
          Compilation(source),
          out var output,
          out var driverDiagnostics);

        return driverDiagnostics
          .Concat(run.GetRunResult().Diagnostics)
          .Concat(output.GetDiagnostics())
          .Where(diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning)
          .ToImmutableArray();
    }

    /// <summary>
    /// The source as a tree with the namespace the tests write attributes from. An incremental check builds both
    /// compilations over the same tree, so a <c>Location</c> compares equal and the check is about the models.
    /// </summary>
    public static SyntaxTree Parse(string source)
    {
        return CSharpSyntaxTree.ParseText(
          source.Contains("using Keel.Attributes;") ? source : "using Keel.Attributes;\n" + source);
    }

    public static CSharpCompilation Compilation(params SyntaxTree[] trees)
    {
        return CSharpCompilation.Create(
          "Generated",
          trees,
          References(),
          new CSharpCompilationOptions(
            OutputKind.DynamicallyLinkedLibrary,
            nullableContextOptions: NullableContextOptions.Enable));
    }

    private static CSharpCompilation Compilation(string source) => Compilation(Parse(source));

    private static ImmutableArray<MetadataReference> References()
    {
        var trusted = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;

        var references = trusted
          .Split(Path.PathSeparator)
          .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
          .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
          .ToList();

        references.Add(MetadataReference.CreateFromFile(typeof(Keel.Models.Common.BindableBase).Assembly.Location));

        return [.. references];
    }
}
