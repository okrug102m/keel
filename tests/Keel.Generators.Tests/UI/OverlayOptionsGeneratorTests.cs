using Xunit;

namespace Keel.Generators.Tests;

public class OverlayOptionsGeneratorTests
{
    [Fact]
    public void Attribute_GeneratesTheOptionsSource()
    {
        const string source = """
            using Keel.Abstractions.Models;
            using Keel.Attributes;
            using Keel.Models.Overlays;

            namespace Sample;

            [Overlay(Placement = OverlayPlacement.BottomRight, Width = 220, Height = 140, Draggable = true, Modal = false)]
            public sealed partial class CallViewModel
            {
            }
            """;

        var text = GeneratorHarness.Generate(source, new OverlayOptionsGenerator());

        Assert.Contains("global::Keel.Abstractions.Models.IOverlayOptionsSource", text);
        Assert.Contains("Placement = global::Keel.Models.Overlays.OverlayPlacement.BottomRight", text);
        Assert.Contains("Width = 220", text);
        Assert.Contains("Height = 140", text);
        Assert.Contains("Modal = false", text);
        Assert.Contains("Draggable = true", text);
    }

    [Fact]
    public void GeneratedOptions_Compile()
    {
        const string source = """
            using Keel.Abstractions.Models;
            using Keel.Attributes;
            using Keel.Models.Overlays;

            namespace Sample;

            [Overlay(Placement = OverlayPlacement.TopLeft, Inset = 8)]
            public sealed partial class CallViewModel
            {
            }
            """;

        var diagnostics = GeneratorHarness.Compile(source, new OverlayOptionsGenerator());

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void NonPartialType_ReportsKeel014()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            [Overlay]
            public sealed class CallViewModel
            {
            }
            """;

        var diagnostics = GeneratorHarness.Compile(source, new OverlayOptionsGenerator());

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "KEEL014");
    }

    [Fact]
    public void ATypeThatAlreadyImplementsTheSource_CompilesWithoutADuplicateInterface()
    {
        const string source = """
            using Keel.Abstractions.Models;
            using Keel.Attributes;
            using Keel.Models.Overlays;

            namespace Sample;

            [Overlay]
            public sealed partial class CallViewModel : IOverlayOptionsSource
            {
                OverlayOptions IOverlayOptionsSource.Options => new();
            }
            """;

        var text = GeneratorHarness.Generate(source, new OverlayOptionsGenerator());

        Assert.DoesNotContain("IOverlayOptionsSource : IOverlayOptionsSource", text);
        Assert.Empty(GeneratorHarness.Compile(source, new OverlayOptionsGenerator()));
    }
}
