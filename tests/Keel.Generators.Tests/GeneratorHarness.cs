using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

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

    private static CSharpCompilation Compilation(string source)
    {
        return CSharpCompilation.Create(
          "Generated",
          [CSharpSyntaxTree.ParseText(source.Contains("using Keel.Attributes;") ? source : "using Keel.Attributes;\n" + source)],
          References(),
          new CSharpCompilationOptions(
            OutputKind.DynamicallyLinkedLibrary,
            nullableContextOptions: NullableContextOptions.Enable));
    }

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
