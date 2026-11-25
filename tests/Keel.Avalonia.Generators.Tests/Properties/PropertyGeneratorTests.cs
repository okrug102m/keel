using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Keel.Avalonia.Generators.Tests;

public class PropertyGeneratorTests
{
    private const string Attributes = """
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

    [Fact]
    public void StyledProperty_IsGeneratedWithDefaultCoercionAndHooks()
    {
        const string source = """
            public partial class Badge
            {
                [Keel.Attributes.StyledProperty(DefaultValue = 18d, AffectsMeasure = true, Coerce = nameof(CoerceSize), Changed = nameof(OnSizeChanged))]
                public partial double Size { get; set; }

                private static double CoerceSize(object sender, double value) => value;

                private void OnSizeChanged(object args) { }
            }
            """;

        var text = Generate(source);

        Assert.Contains("StyledProperty<double> SizeProperty", text);
        Assert.Contains("defaultValue: 18", text);
        Assert.Contains("coerce: CoerceSize", text);
        Assert.Contains("set => SetValue(SizeProperty, value);", text);
        Assert.Contains("AddClassHandler<Badge>", text);
        Assert.Contains("Layoutable.AffectsMeasure<Badge>(SizeProperty)", text);
    }

    [Fact]
    public void DirectProperty_GeneratesBackingFieldAndSetAndRaise()
    {
        const string source = """
            public partial class Badge
            {
                [Keel.Attributes.DirectProperty]
                public partial int Count { get; set; }
            }
            """;

        var text = Generate(source);

        Assert.Contains("DirectProperty<Badge, int> CountProperty", text);
        Assert.Contains("RegisterDirect<Badge, int>(", text);
        Assert.Contains("private int _count;", text);
        Assert.Contains("SetAndRaise(CountProperty, ref _count, value);", text);
    }

    [Fact]
    public void AttachedProperty_GeneratesGetAndSet()
    {
        const string source = """
            public static partial class Hooks
            {
                [Keel.Attributes.AttachedProperty]
                public static partial bool GetIsPinned(object target);
            }
            """;

        var text = Generate(source);

        Assert.Contains("AttachedProperty<bool> IsPinnedProperty", text);
        Assert.Contains("RegisterAttached<", text);
        Assert.Contains("\"IsPinned\"", text);
        Assert.Contains("public static partial bool GetIsPinned(global::Avalonia.AvaloniaObject target)", text);
        Assert.Contains("public static void SetIsPinned(global::Avalonia.AvaloniaObject target, bool value)", text);
    }

    [Fact]
    public void AttachedProperty_RegistersOnTheGivenHost()
    {
        const string source = """
            public class Canvas
            {
            }

            public static partial class Hooks
            {
                [Keel.Attributes.AttachedProperty(Host = typeof(Canvas))]
                public static partial bool GetIsPinned(object target);
            }
            """;

        var text = Generate(source);

        Assert.Contains("RegisterAttached<global::Avalonia.Controls.Control, global::Canvas, bool>(", text);
    }

    [Fact]
    public void StructOwner_ReportsKeel202()
    {
        const string source = """
            public partial struct Badge
            {
                [Keel.Attributes.StyledProperty]
                public partial double Size { get; set; }
            }
            """;

        var result = Run(source);

        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Id == "KEEL202");
        Assert.Empty(result.Results.Single().GeneratedSources);
    }

    [Fact]
    public void NotPartialType_ReportsKeel200()
    {
        const string source = """
            public class Badge
            {
                [Keel.Attributes.StyledProperty]
                public double Size { get; set; }
            }
            """;

        var result = Run(source);

        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Id == "KEEL200");
        Assert.Empty(result.Results.Single().GeneratedSources);
    }

    [Fact]
    public void PartialStyledProperty_Compiles()
    {
        const string source = """
            public partial class Badge : global::Avalonia.Controls.Control
            {
                [Keel.Attributes.StyledProperty]
                public partial double Size { get; set; }
            }
            """;

        Assert.Empty(Compile(source));
    }

    [Fact]
    public void DirectPropertyWithANonNullableReference_CompilesWithoutWarnings()
    {
        const string source = """
            public partial class Badge : global::Avalonia.Controls.Control
            {
                [Keel.Attributes.DirectProperty]
                public partial string Label { get; set; }
            }
            """;

        Assert.Empty(Compile(source));
    }

    [Fact]
    public void AttachedProperty_Compiles()
    {
        const string source = """
            public static partial class Hooks
            {
                [Keel.Attributes.AttachedProperty]
                public static partial bool GetIsPinned(global::Avalonia.AvaloniaObject target);
            }
            """;

        Assert.Empty(Compile(source));
    }

    [Fact]
    public void NestedOwner_ReportsKeel203()
    {
        const string source = """
            public partial class Outer
            {
                public partial class Badge
                {
                    [Keel.Attributes.StyledProperty]
                    public partial double Size { get; set; }
                }
            }
            """;

        var result = Run(source);

        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Id == "KEEL203");
        Assert.Contains(Compile(source), diagnostic => diagnostic.Id == "KEEL203");
        Assert.Empty(result.Results.Single().GeneratedSources);
    }

    [Fact]
    public void PropertyWithoutPartial_ReportsKeel204()
    {
        const string source = """
            public partial class Badge
            {
                [Keel.Attributes.StyledProperty]
                public double Size { get; set; }
            }
            """;

        var result = Run(source);

        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Id == "KEEL204");
        Assert.Contains(Compile(source), diagnostic => diagnostic.Id == "KEEL204");
    }

    private static ImmutableArray<Diagnostic> Compile(string source)
    {
        var compilation = CSharpCompilation.Create(
          "Generated",
          [CSharpSyntaxTree.ParseText(source), CSharpSyntaxTree.ParseText(Attributes)],
          References(),
          new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var driver = CSharpGeneratorDriver.Create(new PropertyGenerator());
        var run = driver.RunGeneratorsAndUpdateCompilation(compilation, out var output, out var driverDiagnostics);

        return driverDiagnostics
          .Concat(run.GetRunResult().Diagnostics)
          .Concat(output.GetDiagnostics())
          .Where(diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning && diagnostic.Id != "CS0436")
          .ToImmutableArray();
    }

    private static string Generate(string source)
    {
        var result = Run(source);

        return string.Join(
          "\n",
          result.Results.Single().GeneratedSources.Select(generated => generated.SourceText.ToString()));
    }

    private static GeneratorDriverRunResult Run(string source)
    {
        var compilation = CSharpCompilation.Create(
          "Generated",
          [CSharpSyntaxTree.ParseText(source), CSharpSyntaxTree.ParseText(Attributes)],
          References(),
          new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var driver = CSharpGeneratorDriver.Create(new PropertyGenerator());

        return driver.RunGenerators(compilation).GetRunResult();
    }

    private static ImmutableArray<MetadataReference> References()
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
