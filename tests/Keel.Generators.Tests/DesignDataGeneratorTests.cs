using Xunit;

namespace Keel.Generators.Tests;

public class DesignDataGeneratorTests
{
    [Fact]
    public void ValidFactory_GeneratesTheDesignInstance()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            [DesignData(nameof(CreateDesign))]
            public sealed partial class InboxViewModel
            {
                public static InboxViewModel CreateDesign() => new();
            }
            """;

        var text = GeneratorHarness.Generate(source, new DesignDataGenerator());

        Assert.Contains("DesignInstance { get; } = CreateDesign();", text);
    }

    [Fact]
    public void GeneratedDesignInstance_Compiles()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            [DesignData(nameof(CreateDesign))]
            public sealed partial class InboxViewModel
            {
                public static InboxViewModel CreateDesign() => new();
            }
            """;

        var diagnostics = GeneratorHarness.Compile(source, new DesignDataGenerator());

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void InstanceFactory_ReportsKeel040()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            [DesignData(nameof(CreateDesign))]
            public sealed partial class InboxViewModel
            {
                public InboxViewModel CreateDesign() => new();
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new DesignDataGenerator());

        var diagnostic = Assert.Single(diagnostics, candidate => candidate.Id == "KEEL040");
        Assert.Contains("CreateDesign", GeneratorHarness.Message(diagnostic), StringComparison.Ordinal);
    }

    [Fact]
    public void FactoryWithAnotherReturnType_ReportsKeel040()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            [DesignData(nameof(CreateDesign))]
            public sealed partial class InboxViewModel
            {
                public static object CreateDesign() => new object();
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new DesignDataGenerator());

        Assert.Contains(diagnostics, candidate => candidate.Id == "KEEL040");
    }

    [Fact]
    public void NonPartialType_ReportsKeel001()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            [DesignData(nameof(CreateDesign))]
            public sealed class InboxViewModel
            {
                public static InboxViewModel CreateDesign() => new();
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new DesignDataGenerator());

        Assert.Contains(diagnostics, candidate => candidate.Id == "KEEL001");
    }
}
