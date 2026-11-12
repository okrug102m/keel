using Keel.Attributes;
using Keel.Models;

namespace Keel.Tests;

public class DependsOnTests
{
    [Fact]
    public void SourceChangedThroughTheGeneratedSetter_NotifiesTheDependent()
    {
        var viewModel = new ListViewModel();
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        viewModel.SearchText = "abc";

        Assert.Equal([nameof(ListViewModel.SearchText), nameof(ListViewModel.IsSearchEmpty)], raised);
    }

    [Fact]
    public void SourceChangedOutsideTheSetter_NotifiesTheDependent()
    {
        var viewModel = new ListViewModel();
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        viewModel.NotifyItemsChanged();

        Assert.Contains(nameof(ListViewModel.Total), raised);
    }

    [Fact]
    public void EmptyName_NotifiesEveryDependentOfTheType()
    {
        var viewModel = new ListViewModel();
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        viewModel.NotifyEverythingChanged();

        Assert.Contains(nameof(ListViewModel.IsSearchEmpty), raised);
        Assert.Contains(nameof(ListViewModel.Total), raised);
    }

    [Fact]
    public void DependentCommand_GetsCanExecuteChanged()
    {
        var viewModel = new ListViewModel();
        var raised = 0;
        viewModel.ClearSearchCommand.CanExecuteChanged += (_, _) => raised++;

        viewModel.SearchText = "abc";

        Assert.Equal(1, raised);
    }

    [Fact]
    public void Cycle_NotifiesEachMemberOnce()
    {
        var viewModel = new CycleViewModel();
        var raised = new Dictionary<string, int>(StringComparer.Ordinal);
        viewModel.PropertyChanged += (_, args) =>
        {
            var name = args.PropertyName ?? string.Empty;
            raised[name] = raised.GetValueOrDefault(name) + 1;
        };

        viewModel.First = 1;

        Assert.Equal(1, raised[nameof(CycleViewModel.First)]);
        Assert.Equal(1, raised[nameof(CycleViewModel.FirstView)]);
        Assert.Equal(1, raised[nameof(CycleViewModel.SecondView)]);
    }

    [Fact]
    public void DependentsFromTheBaseClass_WorkInTheDerivedOne()
    {
        var viewModel = new DerivedViewModel();
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        viewModel.Text = "abc";

        Assert.Contains(nameof(DerivedViewModel.HasText), raised);
        Assert.Contains(nameof(DerivedViewModel.IsBlank), raised);
    }

    [Fact]
    public void DeclaredThroughNotifiesAndDependsOn_NotifiesOnce()
    {
        // _searchText объявляет зависимость через [Notifies], а IsSearchEmpty — через [DependsOn]: это
        // одно и то же ребро, поэтому событие должно быть одно.
        var viewModel = new ListViewModel();
        var raised = 0;
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ListViewModel.IsSearchEmpty))
            {
                raised++;
            }
        };

        viewModel.SearchText = "abc";

        Assert.Equal(1, raised);
    }

    [Fact]
    public void CommandWithAReferenceParameter_IgnoresNull()
    {
        var viewModel = new ListViewModel();

        viewModel.AcceptCommand.Execute(null);

        Assert.Null(viewModel.Accepted);
    }

    [Fact]
    public void CommandWithAReferenceParameter_RunsTheMethod()
    {
        var viewModel = new ListViewModel();

        viewModel.AcceptCommand.Execute("hello");

        Assert.Equal("hello", viewModel.Accepted);
    }

    [Fact]
    public void CommandWithAValueParameter_RunsTheMethod()
    {
        var viewModel = new ListViewModel();

        viewModel.ScaleToCommand.Execute(2.5);

        Assert.Equal(2.5, viewModel.Scale);
    }
}

/// <summary>
/// One screen with the shapes of <c>[DependsOn]</c>: a computed property, a computed property over a
/// manual notification, and a command.
/// </summary>
public partial class ListViewModel : BindableBase
{
    [Observable]
    [Notifies(nameof(IsSearchEmpty))]
    private string _searchText = "x";

    [Observable]
    private int _selectedIndex;

    [Observable]
    private double _scale;

    public List<string> Items { get; } = ["alpha", "beta"];

    public string? Accepted { get; private set; }

    [DependsOn(nameof(SearchText))]
    public bool IsSearchEmpty => SearchText.Length == 0;

    [DependsOn(nameof(Items))]
    public int Total => Items.Count;

    [DependsOn(nameof(SelectedIndex), nameof(Items))]
    public string? SelectedItem => SelectedIndex < Items.Count ? Items[SelectedIndex] : null;

    [Command]
    [DependsOn(nameof(SearchText))]
    private void ClearSearch() => SearchText = string.Empty;

    [Command(CanExecute = nameof(CanAccept))]
    private void Accept(string text) => Accepted = text;

    [Command]
    private void ScaleTo(double factor) => Scale = factor;

    private static bool CanAccept(string text) => text.Length > 0;

    public void NotifyItemsChanged() => OnPropertyChanged(nameof(Items));

    public void NotifyEverythingChanged() => OnPropertyChanged(string.Empty);
}

/// <summary>
/// Two members that depend on each other: the guard has to stop the cascade.
/// </summary>
public partial class CycleViewModel : BindableBase
{
    [Observable]
    private int _first;

    [Observable]
    private int _second;

    [DependsOn(nameof(First), nameof(SecondView))]
    public int FirstView => First;

    [DependsOn(nameof(FirstView))]
    public int SecondView => Second;
}

/// <summary>
/// The base class declares its own dependent member, the derived one adds another over the same source.
/// </summary>
public partial class BaseTextViewModel : BindableBase
{
    [Observable]
    private string? _text;

    [DependsOn(nameof(Text))]
    public bool HasText => !string.IsNullOrEmpty(Text);
}

public partial class DerivedViewModel : BaseTextViewModel
{
    [Observable]
    private int _count;

    [DependsOn(nameof(Text), nameof(Count))]
    public bool IsBlank => Count == 0 && !HasText;
}
