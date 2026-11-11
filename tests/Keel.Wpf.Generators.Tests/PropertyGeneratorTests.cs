using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Keel.Wpf.Generators.Tests;

public class PropertyGeneratorTests
{
    private const string Attributes = """
        namespace Keel.Attributes
        {
            [System.AttributeUsage(System.AttributeTargets.Property)]
            public sealed class DependencyPropertyAttribute : System.Attribute
            {
                public object? DefaultValue { get; set; }
                public string? Changed { get; set; }
                public string? Coerce { get; set; }
                public bool BindsTwoWayByDefault { get; set; }
                public bool Inherits { get; set; }
                public bool AffectsRender { get; set; }
                public bool AffectsMeasure { get; set; }
            }

            [System.AttributeUsage(System.AttributeTargets.Method)]
            public sealed class AttachedPropertyAttribute : System.Attribute
            {
                public object? DefaultValue { get; set; }
                public string? Changed { get; set; }
                public bool Inherits { get; set; }
            }
        }
        """;

    [Fact]
    public void DependencyProperty_IsGeneratedFromAPartialProperty()
    {
        const string source = """
            public partial class Badge
            {
                [Keel.Attributes.DependencyProperty(DefaultValue = 7, BindsTwoWayByDefault = true, Changed = nameof(OnCountChanged))]
                public partial int Count { get; set; }

                private static void OnCountChanged(object target, object args) { }
            }
            """;

        var text = Generate(source);

        Assert.Contains("DependencyProperty CountProperty", text);
        Assert.Contains("defaultValue: 7", text);
        Assert.Contains("BindsTwoWayByDefault", text);
        Assert.Contains("propertyChangedCallback: OnCountChanged", text);
        Assert.Contains("public partial int Count", text);
        Assert.Contains("get => (int)GetValue(CountProperty);", text);
    }

    [Fact]
    public void DependencyProperty_CarriesTheCoercionAndFlags()
    {
        const string source = """
            public partial class Badge
            {
                [Keel.Attributes.DependencyProperty(DefaultValue = 18d, AffectsRender = true, Coerce = nameof(CoerceSize))]
                public partial double Size { get; set; }

                private static object CoerceSize(object target, object value) => value;
            }
            """;

        var text = Generate(source);

        Assert.Contains("defaultValue: 18", text);
        Assert.Contains("AffectsRender", text);
        Assert.Contains("coerceValueCallback: CoerceSize", text);
    }

    [Fact]
    public void AttachedProperty_GeneratesRegisterAttachedAndAccessors()
    {
        const string source = """
            public static partial class Hooks
            {
                [Keel.Attributes.AttachedProperty(Changed = nameof(OnPinnedChanged))]
                public static partial bool GetIsPinned(object target);

                private static void OnPinnedChanged(object target, object args) { }
            }
            """;

        var text = Generate(source);

        Assert.Contains("RegisterAttached(", text);
        Assert.Contains("\"IsPinned\"", text);
        Assert.Contains("public static partial bool GetIsPinned(global::System.Windows.DependencyObject target)", text);
        Assert.Contains("public static void SetIsPinned(global::System.Windows.DependencyObject target, bool value)", text);
    }

    [Fact]
    public void NotPartialType_ReportsKeel300()
    {
        const string source = """
            public class Badge
            {
                [Keel.Attributes.DependencyProperty]
                public int Count { get; set; }
            }
            """;

        var result = Run(source);

        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Id == "KEEL300");
        Assert.Empty(result.Results.Single().GeneratedSources);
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

        return trusted
          .Split(Path.PathSeparator)
          .Where(path => path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
          .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
          .ToImmutableArray();
    }
}
