using Xunit;

namespace Keel.Generators.Tests;

public class DependentNotificationsGeneratorTests
{
    private const string Source = """
        using Keel.Attributes;

        namespace Sample;

        public partial class Screen : Keel.Models.BindableBase
        {
            [Observable]
            private string _query = string.Empty;

            [DependsOn(nameof(Query))]
            public bool IsEmpty => Query.Length == 0;

            [Command]
            [DependsOn(nameof(Query))]
            private void Clear() => Query = string.Empty;
        }
        """;

    [Fact]
    public void DependsOn_EmitsTheOverrideWithBothKindsOfDependents()
    {
        var text = GeneratorHarness.Generate(Source, new DependentNotificationsGenerator());

        Assert.Contains("protected override void RaiseDependentNotifications(string? propertyName)", text);
        Assert.Contains("base.RaiseDependentNotifications(propertyName);", text);
        Assert.Contains("case \"Query\":", text);
        Assert.Contains("if (MarkDependentNotified(nameof(IsEmpty))) { OnPropertyChanged(nameof(IsEmpty)); }", text);
        Assert.Contains("if (MarkDependentNotified(nameof(ClearCommand))) { ClearCommand.NotifyCanExecuteChanged(); }", text);
    }

    [Fact]
    public void DependsOn_GeneratesCodeThatCompiles()
    {
        var diagnostics = GeneratorHarness.Compile(
          Source,
          new ObservablePropertyGenerator(),
          new CommandGenerator(),
          new DependentNotificationsGenerator());

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void EmptyName_NotifiesEveryDependent()
    {
        var text = GeneratorHarness.Generate(Source, new DependentNotificationsGenerator());

        Assert.Contains("if (string.IsNullOrEmpty(propertyName))", text);
    }

    [Fact]
    public void UnknownSource_ReportsKeel030()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public partial class Screen : Keel.Models.BindableBase
            {
                [DependsOn(nameof(Missing))]
                public bool IsEmpty => true;
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new DependentNotificationsGenerator());

        var diagnostic = Assert.Single(diagnostics, candidate => candidate.Id == "KEEL030");
        Assert.Contains("Missing", GeneratorHarness.Message(diagnostic), StringComparison.Ordinal);
    }

    [Fact]
    public void EmptyList_ReportsKeel031()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public partial class Screen : Keel.Models.BindableBase
            {
                [DependsOn]
                public bool IsEmpty => true;
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new DependentNotificationsGenerator());

        Assert.Contains(diagnostics, candidate => candidate.Id == "KEEL031");
    }

    [Fact]
    public void MethodWithoutRelayCommand_ReportsKeel032()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public partial class Screen : Keel.Models.BindableBase
            {
                [Observable]
                private string _query = string.Empty;

                [DependsOn(nameof(Query))]
                private void Clear() => Query = string.Empty;
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new DependentNotificationsGenerator());

        Assert.Contains(diagnostics, candidate => candidate.Id == "KEEL032");
    }

    [Fact]
    public void TypeWithoutBindableBase_ReportsKeel004()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public partial class Screen
            {
                [DependsOn(nameof(Name))]
                public bool IsEmpty => true;

                public string Name { get; set; } = string.Empty;
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new DependentNotificationsGenerator());

        Assert.Contains(diagnostics, candidate => candidate.Id == "KEEL004");
    }

    [Fact]
    public void NestedNotifiableSource_EmitsTheSubscription()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public partial class Screen : Keel.Models.BindableBase
            {
                public Keel.Models.BusyState Loading { get; } = new();

                [DependsOn(nameof(Loading))]
                public bool IsIdle => !Loading.IsBusy;
            }
            """;

        var text = GeneratorHarness.Generate(source, new DependentNotificationsGenerator());

        Assert.Contains("protected override void SubscribeDependentSources()", text);
        Assert.Contains("SubscribeToSource(nameof(Loading), Loading);", text);
        Assert.Contains("case \"Loading\":", text);
    }

    [Fact]
    public void NestedNotifiableSource_GeneratesCodeThatCompiles()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public partial class Screen : Keel.Models.BindableBase
            {
                public Keel.Models.BusyState Loading { get; } = new();

                [DependsOn(nameof(Loading))]
                public bool IsIdle => !Loading.IsBusy;
            }
            """;

        var diagnostics = GeneratorHarness.Compile(source, new DependentNotificationsGenerator());

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void PlainFieldSource_ReportsKeel034()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public partial class Screen : Keel.Models.BindableBase
            {
                private int _count;

                [DependsOn(nameof(_count))]
                public bool IsZero => _count == 0;
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new DependentNotificationsGenerator());

        var diagnostic = Assert.Single(diagnostics, candidate => candidate.Id == "KEEL034");
        Assert.Contains("_count", GeneratorHarness.Message(diagnostic), StringComparison.Ordinal);
    }

    [Fact]
    public void NonPartialType_ReportsKeel001()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public class Screen : Keel.Models.BindableBase
            {
                [DependsOn(nameof(Name))]
                public bool IsEmpty => true;

                public string Name { get; set; } = string.Empty;
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new DependentNotificationsGenerator());

        Assert.Contains(diagnostics, candidate => candidate.Id == "KEEL001");
    }

    [Fact]
    public void ItemsFlag_SubscribesToTheItemsOfTheCollection()
    {
        const string source = """
            using System.Collections.ObjectModel;
            using Keel.Attributes;

            namespace Sample;

            public partial class Screen : Keel.Models.BindableBase
            {
                public ObservableCollection<Row> Rows { get; } = [];

                [DependsOn(nameof(Rows), Items = true)]
                public int SelectedCount => 0;
            }

            public sealed class Row : Keel.Models.BindableBase
            {
            }
            """;

        var text = GeneratorHarness.Generate(source, new DependentNotificationsGenerator());

        Assert.Contains("SubscribeToSource(nameof(Rows), Rows, watchItems: true);", text);
        Assert.Contains("case \"Rows\":", text);
    }

    [Fact]
    public void ItemsFlagOnANonCollection_ReportsKeel036()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public partial class Screen : Keel.Models.BindableBase
            {
                [Observable]
                private string _query = string.Empty;

                [DependsOn(nameof(Query), Items = true)]
                public bool IsEmpty => Query.Length == 0;
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new DependentNotificationsGenerator());

        var diagnostic = Assert.Single(diagnostics, candidate => candidate.Id == "KEEL036");
        Assert.Contains("Query", GeneratorHarness.Message(diagnostic), StringComparison.Ordinal);
    }
}
