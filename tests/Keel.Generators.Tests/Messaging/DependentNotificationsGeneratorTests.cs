using Xunit;

namespace Keel.Generators.Tests;

public class DependentNotificationsGeneratorTests
{
    private const string Source = """

        namespace Sample;

        public partial class Screen : Keel.Models.Common.BindableBase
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
    public void DependsOn_MarksTheTypeAsHavingDependents()
    {
        var text = GeneratorHarness.Generate(Source, new DependentNotificationsGenerator());

        Assert.Contains("protected override bool HasDependents => true;", text);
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

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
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

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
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

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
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

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
            {
                public Keel.Models.Common.BusyState Loading { get; } = new();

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

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
            {
                public Keel.Models.Common.BusyState Loading { get; } = new();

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

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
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

            namespace Sample;

            public class Screen : Keel.Models.Common.BindableBase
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
    public void ObservableFieldSource_IsNormalizedToTheGeneratedProperty()
    {
        const string source = """

            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
            {
                [Observable]
                private int _count;

                [DependsOn(nameof(_count))]
                public bool IsEmpty => Count == 0;
            }
            """;

        var text = GeneratorHarness.Generate(
          source,
          new ObservablePropertyGenerator(),
          new DependentNotificationsGenerator());

        Assert.Contains("case \"Count\":", text);
        Assert.DoesNotContain("case \"_count\":", text);
    }
}
