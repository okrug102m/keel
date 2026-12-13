using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Keel.Avalonia.Generators.Tests;

/// <summary>
/// Compiles a source with the attribute declarations it needs, so the tests check the generator without the
/// Avalonia package: the attributes are the only Keel type the property generator binds to.
/// </summary>
internal static class PropertyGeneratorHarness
{
    /// <summary>The attribute declarations the sources of these tests use.</summary>
    internal const string Attributes = """
        namespace Keel.Attributes
        {
            [System.AttributeUsage(System.AttributeTargets.Property)]
            public sealed class StyledPropertyAttribute : System.Attribute
            {
                public object? DefaultValue { get; set; }
                public bool Inherits { get; set; }
                public string? Changed { get; set; }
                public string? Coerce { get; set; }
                public bool AffectsRender { get; set; }
                public bool AffectsMeasure { get; set; }
            }

            [System.AttributeUsage(System.AttributeTargets.Property)]
            public sealed class DirectPropertyAttribute : System.Attribute
            {
                public string? Changed { get; set; }
            }

            [System.AttributeUsage(System.AttributeTargets.Method)]
            public sealed class AttachedPropertyAttribute : System.Attribute
            {
                public object? DefaultValue { get; set; }
                public bool Inherits { get; set; }
                public string? Changed { get; set; }
                public System.Type? Host { get; set; }
            }
        }
        """;

    /// <summary>
    /// The source and the attribute declarations as trees. An incremental check builds both compilations over
    /// the same trees, so a <c>Location</c> compares equal and the check is about the models.
    /// </summary>
    public static SyntaxTree[] Trees(string source) => [CSharpSyntaxTree.ParseText(source), CSharpSyntaxTree.ParseText(Attributes)];

    public static CSharpCompilation Compilation(params SyntaxTree[] trees)
    {
        return CSharpCompilation.Create(
          "Generated",
          trees,
          References(),
          new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
    }

    public static ImmutableArray<Diagnostic> Compile(string source)
    {
        var driver = CSharpGeneratorDriver.Create(new PropertyGenerator());
        var run = driver.RunGeneratorsAndUpdateCompilation(Compilation(Trees(source)), out var output, out var driverDiagnostics);

        return driverDiagnostics
          .Concat(run.GetRunResult().Diagnostics)
          .Concat(output.GetDiagnostics())
          .Where(diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning && diagnostic.Id != "CS0436")

          // CS1701: Avalonia is built for net10.0, the harness compiles against the running net11.0
          // framework, so the compiler reports the assembly unification it would apply anyway. It is about
          // the reference set, not about the code the generator wrote.
          .Where(diagnostic => diagnostic.Id != "CS1701")
          .ToImmutableArray();
    }

    public static string Generate(string source)
    {
        var result = Run(source);

        return string.Join(
          "\n",
          result.Results.Single().GeneratedSources.Select(generated => generated.SourceText.ToString()));
    }

    public static GeneratorDriverRunResult Run(string source)
    {
        var driver = CSharpGeneratorDriver.Create(new PropertyGenerator());

        return driver.RunGenerators(Compilation(Trees(source))).GetRunResult();
    }

    public static ImmutableArray<MetadataReference> References()
    {
        var trusted = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;

        List<string> paths = trusted
          .Split(Path.PathSeparator)
          .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
          .ToList();

        foreach (var assembly in new[]
        {
            typeof(global::Avalonia.AvaloniaObject).Assembly,
            typeof(global::Avalonia.Controls.Control).Assembly,
            typeof(global::Avalonia.Visual).Assembly,
            typeof(global::Avalonia.Layout.Layoutable).Assembly,
        })
        {
            if (!paths.Contains(assembly.Location, StringComparer.Ordinal))
            {
                paths.Add(assembly.Location);
            }
        }

        return paths
          .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
          .ToImmutableArray();
    }
}
