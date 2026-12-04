using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Xunit;

namespace Keel.Avalonia.Generators.Tests;

public class PropertyGeneratorTests
{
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


    [Fact]
    public void InternalStyledProperty_KeepsDeclaredAccessibility()
    {
        const string source = """
            public partial class Badge : global::Avalonia.Controls.Control
            {
                [Keel.Attributes.StyledProperty]
                internal partial double Size { get; set; }
            }
            """;

        Assert.Contains("internal partial double Size", Generate(source));
        Assert.Empty(Compile(source));
    }

    [Fact]
    public void AttachedMethodWithoutPartial_ReportsKeel206()
    {
        const string source = """
            public static partial class Hooks
            {
                [Keel.Attributes.AttachedProperty]
                public static bool GetIsPinned(global::Avalonia.AvaloniaObject target);
            }
            """;

        var result = Run(source);

        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Id == "KEEL206");
        Assert.Empty(result.Results.Single().GeneratedSources);
    }

    [Fact]
    public void FloatDefault_GetsTheFloatSuffix()
    {
        const string source = """
            public partial class Badge : global::Avalonia.Controls.Control
            {
                [Keel.Attributes.StyledProperty(DefaultValue = 1.5f)]
                public partial float Size { get; set; }
            }
            """;

        Assert.Contains("defaultValue: 1.5f", Generate(source));
        Assert.Empty(Compile(source));
    }

    [Fact]
    public void EnumDefault_IsWrittenAsTheEnumMember()
    {
        const string source = """
            public enum BadgeMode
            {
                Small,
                Large,
            }

            public partial class Badge : global::Avalonia.Controls.Control
            {
                [Keel.Attributes.StyledProperty(DefaultValue = BadgeMode.Large)]
                public partial BadgeMode Mode { get; set; }
            }
            """;

        Assert.Contains("defaultValue: global::BadgeMode.Large", Generate(source));
        Assert.Empty(Compile(source));
    }

    [Fact]
    public void ExplicitNullForAValueType_ReportsKeel201()
    {
        const string source = """
            public partial class Badge : global::Avalonia.Controls.Control
            {
                [Keel.Attributes.StyledProperty(DefaultValue = null)]
                public partial int Size { get; set; }
            }
            """;

        var result = Run(source);

        Assert.Contains(result.Diagnostics, diagnostic => diagnostic.Id == "KEEL201");
    }

    [Fact]
    public void DirectProperty_DoesNotCollideWithAUserField()
    {
        const string source = """
            public partial class Badge : global::Avalonia.Controls.Control
            {
                private int _count = 1;

                public int Raw => _count;

                [Keel.Attributes.DirectProperty]
                public partial int Count { get; set; }
            }
            """;

        Assert.Contains("private int __count;", Generate(source));
        Assert.Empty(Compile(source));
    }

    private static ImmutableArray<Diagnostic> Compile(string source) => PropertyGeneratorHarness.Compile(source);

    private static string Generate(string source) => PropertyGeneratorHarness.Generate(source);

    private static GeneratorDriverRunResult Run(string source) => PropertyGeneratorHarness.Run(source);
}
