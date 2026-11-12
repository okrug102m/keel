using Xunit;

namespace Keel.Generators.Tests;

public class ObservablePropertyGeneratorTests
{
    [Fact]
    public void PartialPropertyWithAnInitializer_ReportsKeel021()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public partial class Screen : Keel.Models.BindableBase
            {
                [Observable]
                public partial string Name { get; set; } = "x";
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new ObservablePropertyGenerator());

        var diagnostic = Assert.Single(diagnostics, candidate => candidate.Id == "KEEL021");
        var message = GeneratorHarness.Message(diagnostic);

        Assert.Contains("'Name'", message, StringComparison.Ordinal);
        Assert.Contains("private <type> name = ...;", message, StringComparison.Ordinal);
        Assert.Contains("generates property 'Name'", message, StringComparison.Ordinal);
    }

    [Fact]
    public void FieldForm_KeepsTheInitializer()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public partial class Screen : Keel.Models.BindableBase
            {
                [Observable]
                private string _name = "x";
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new ObservablePropertyGenerator());

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void PartialPropertyWithAnInitializer_StillReportsTheFieldNameThatWouldWork()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public partial class Screen : Keel.Models.BindableBase
            {
                [Observable]
                public partial string SearchText { get; set; } = string.Empty;
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new ObservablePropertyGenerator());

        var diagnostic = Assert.Single(diagnostics, candidate => candidate.Id == "KEEL021");
        Assert.Contains("searchText", GeneratorHarness.Message(diagnostic), StringComparison.Ordinal);
    }
}
