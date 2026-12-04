using Xunit;

namespace Keel.Generators.Tests;

public class ObservablePropertyGeneratorTests
{
    [Fact]
    public void PartialPropertyWithAnInitializer_ReportsKeel021()
    {
        const string source = """

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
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
    public void ObservableSetter_UsesCachedEventArgumentsAndRaisesBothNotifications()
    {
        const string source = """

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
            {
                [Observable]
                private int _count;
            }
            """;

        var text = GeneratorHarness.Generate(source, new ObservablePropertyGenerator());

        Assert.Contains(
          "private static readonly global::System.ComponentModel.PropertyChangedEventArgs __CountChanged = new(nameof(Count));",
          text);
        Assert.Contains(
          "private static readonly global::System.ComponentModel.PropertyChangingEventArgs __CountChanging = new(nameof(Count));",
          text);
        Assert.Contains("OnPropertyChanging(__CountChanging);", text);
        Assert.Contains("OnPropertyChanged(__CountChanged);", text);
        Assert.DoesNotContain("SetProperty(ref _count", text);
    }

    [Fact]
    public void Notifies_EmitsTheGuardedPropertyCall()
    {
        const string source = """

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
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

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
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

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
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
    public void CompareWith_RevalidatesTheDependentMemberFromTheSourceSetter()
    {
        const string source = """

            namespace Sample;

            public partial class Form : Keel.Models.Validation.ValidatableBase
            {
                [Observable]
                public partial string? Password { get; set; }

                [Observable]
                [CompareWith(nameof(Password))]
                public partial string? Confirmation { get; set; }
            }
            """;

        var text = GeneratorHarness.Generate(source, new ObservablePropertyGenerator());

        // One check lives in the setter of Confirmation and another in the setter of Password: the pair is re-checked
        // when either of the two changes.
        Assert.Equal(2, Count(text, "validatable.ValidateProperty(Confirmation, nameof(Confirmation));"));
        Assert.Equal(1, Count(text, "validatable.ValidateProperty(Password, nameof(Password));"));
    }

    [Fact]
    public void CompareWith_UnknownTarget_ReportsKeel035()
    {
        const string source = """

            namespace Sample;

            public partial class Form : Keel.Models.Validation.ValidatableBase
            {
                [Observable]
                [CompareWith("Missing")]
                public partial string? Confirmation { get; set; }
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new ObservablePropertyGenerator());

        var diagnostic = Assert.Single(diagnostics, candidate => candidate.Id == "KEEL035");
        Assert.Contains("Missing", GeneratorHarness.Message(diagnostic), StringComparison.Ordinal);
    }

    [Fact]
    public void ValidationAttributeOnAField_ReportsKeel023()
    {
        const string source = """
            using System.ComponentModel.DataAnnotations;

            namespace Sample;

            public partial class Form : Keel.Models.Validation.ValidatableBase
            {
                [Observable]
                [Required]
                private string? _name;
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new ObservablePropertyGenerator());

        var diagnostic = Assert.Single(diagnostics, candidate => candidate.Id == "KEEL023");
        var message = GeneratorHarness.Message(diagnostic);

        Assert.Contains("'_name'", message, StringComparison.Ordinal);
        Assert.Contains("'Name'", message, StringComparison.Ordinal);
    }

    private static int Count(string text, string value)
    {
        var count = 0;

        for (var index = text.IndexOf(value, StringComparison.Ordinal); index >= 0; index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    [Fact]
    public void FieldForm_KeepsTheInitializer()
    {
        const string source = """

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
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

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
            {
                [Observable]
                public partial string SearchText { get; set; } = string.Empty;
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new ObservablePropertyGenerator());

        var diagnostic = Assert.Single(diagnostics, candidate => candidate.Id == "KEEL021");
        Assert.Contains("searchText", GeneratorHarness.Message(diagnostic), StringComparison.Ordinal);
    }

    [Fact]
    public void NotifiesAPrivateMemberOfABaseType_ReportsKeel033()
    {
        const string source = """
            namespace Sample;

            public partial class Screen : BaseScreen
            {
                [Observable]
                [Notifies("Secret")]
                private string _name = string.Empty;
            }

            public partial class BaseScreen : Keel.Models.Common.BindableBase
            {
                private string Secret { get; set; } = string.Empty;
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new ObservablePropertyGenerator());
        var compiled = GeneratorHarness.Compile(source, new ObservablePropertyGenerator());

        var diagnostic = Assert.Single(diagnostics, candidate => candidate.Id == "KEEL033");
        Assert.Contains("Secret", GeneratorHarness.Message(diagnostic), StringComparison.Ordinal);
        Assert.Contains(compiled, candidate => candidate.Id == "KEEL033");
        Assert.DoesNotContain(compiled, candidate => candidate.Id == "CS0122");
    }

    [Fact]
    public void InitSetter_ReportsKeel022()
    {
        const string source = """

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
            {
                [Observable]
                public partial int Count { get; init; }
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new ObservablePropertyGenerator());

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "KEEL022");
    }

    [Fact]
    public void FileLocalOwner_ReportsKeel008()
    {
        const string source = """

            namespace Sample;

            file partial class Screen : Keel.Models.Common.BindableBase
            {
                [Observable]
                private int _count;
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new ObservablePropertyGenerator());

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "KEEL008");
    }
}
