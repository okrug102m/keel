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
    public void Notifies_EmitsTheGuardedPropertyCall()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public partial class Screen : Keel.Models.BindableBase
            {
                [Observable]
                [Notifies(nameof(IsEmpty))]
                private string _query = string.Empty;

                public bool IsEmpty => Query.Length == 0;
            }
            """;

        var text = GeneratorHarness.Generate(source, new ObservablePropertyGenerator());

        Assert.Contains("if (MarkDependentNotified(nameof(IsEmpty))) { OnPropertyChanged(nameof(IsEmpty)); }", text);
    }

    [Fact]
    public void NotifiesCommandTarget_EmitsTheGuardedCommandCall()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public partial class Screen : Keel.Models.BindableBase
            {
                [Observable]
                [Notifies(nameof(SaveCommand))]
                private string? _name;

                [Command]
                private void Save() { }
            }
            """;

        var text = GeneratorHarness.Generate(source, new ObservablePropertyGenerator());

        Assert.Contains("if (MarkDependentNotified(nameof(SaveCommand))) { SaveCommand.NotifyCanExecuteChanged(); }", text);
    }

    [Fact]
    public void NotifiesUnknownTarget_ReportsKeel033()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public partial class Screen : Keel.Models.BindableBase
            {
                [Observable]
                [Notifies("Missing")]
                private int _count;
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new ObservablePropertyGenerator());

        var diagnostic = Assert.Single(diagnostics, candidate => candidate.Id == "KEEL033");
        Assert.Contains("Missing", GeneratorHarness.Message(diagnostic), StringComparison.Ordinal);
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
