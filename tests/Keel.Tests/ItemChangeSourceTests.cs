using Keel.Attributes;
using Keel.Collections;
using Keel.Models;

namespace Keel.Tests;

/// <summary>
/// A dependent member of a collection follows both changes of the list and changes inside an item, which is
/// what a selected count, a summary or an enabled command computed over the rows needs.
/// </summary>
public class ItemChangeSourceTests
{
    [Fact]
    public void ItemChange_RaisesTheDependentMember()
    {
        var viewModel = new ContactRowsViewModel();
        var row = new ContactRow();
        viewModel.Rows.Add(row);
        var raised = Count(viewModel);

        row.IsSelected = true;

        Assert.Equal(1, raised());
        Assert.Equal(1, viewModel.SelectedCount);
    }

    [Fact]
    public void ItemChange_ReevaluatesTheDependentCommand()
    {
        var viewModel = new ContactRowsViewModel();
        var row = new ContactRow();
        viewModel.Rows.Add(row);
        var raised = 0;
        viewModel.PropertyChanged += (_, _) => { };
        viewModel.ClearSelectionCommand.CanExecuteChanged += (_, _) => raised++;

        row.IsSelected = true;

        Assert.Equal(1, raised);
        Assert.True(viewModel.ClearSelectionCommand.CanExecute(null));
    }

    [Fact]
    public void BoundCommandAlone_ActivatesTheDependentSources()
    {
        // The view may bind only the command: then there is no PropertyChanged subscription, and the
        // [DependsOn] sources are hooked up by the very read of the command property.
        var viewModel = new ContactRowsViewModel();
        var row = new ContactRow();
        var raised = 0;
        viewModel.ClearSelectionCommand.CanExecuteChanged += (_, _) => raised++;

        viewModel.Rows.Add(row);
        row.IsSelected = true;

        Assert.Equal(2, raised);
        Assert.True(viewModel.ClearSelectionCommand.CanExecute(null));
    }

    [Fact]
    public void ItemAdded_IsFollowed()
    {
        var viewModel = new ContactRowsViewModel();
        var row = new ContactRow();
        viewModel.Rows.Add(row);
        var raised = Count(viewModel);

        row.IsSelected = true;

        Assert.Equal(1, raised());
    }

    [Fact]
    public void ItemRemoved_IsNotFollowed()
    {
        var viewModel = new ContactRowsViewModel();
        var row = new ContactRow();
        viewModel.Rows.Add(row);
        viewModel.Rows.Remove(row);
        var raised = Count(viewModel);

        row.IsSelected = true;

        Assert.Equal(0, raised());
    }

    [Fact]
    public void ReplacedItem_IsFollowed_AndTheOldOneIsNot()
    {
        var viewModel = new ContactRowsViewModel();
        var original = new ContactRow();
        var replacement = new ContactRow();
        viewModel.Rows.Add(original);

        viewModel.Rows[0] = replacement;
        var raised = Count(viewModel);

        original.IsSelected = true;
        Assert.Equal(0, raised());

        replacement.IsSelected = true;
        Assert.Equal(1, raised());
    }

    [Fact]
    public void MovedItem_IsStillFollowed()
    {
        var viewModel = new ContactRowsViewModel();
        var first = new ContactRow();
        var second = new ContactRow();
        viewModel.Rows.Add(first);
        viewModel.Rows.Add(second);

        viewModel.Rows.Move(0, 1);
        var raised = Count(viewModel);

        first.IsSelected = true;
        second.IsSelected = true;

        Assert.Equal(2, raised());
    }

    [Fact]
    public void ReplaceAll_FollowsTheNewItemsOnly()
    {
        var viewModel = new ContactRowsViewModel();
        var old = new ContactRow();
        viewModel.Rows.Add(old);

        var first = new ContactRow();
        var second = new ContactRow();
        viewModel.Rows.ReplaceAll([first, second]);
        var raised = Count(viewModel);

        old.IsSelected = true;
        Assert.Equal(0, raised());

        first.IsSelected = true;
        second.IsSelected = true;
        Assert.Equal(2, raised());
    }

    [Fact]
    public void SyncBy_KeepsTheReusedInstanceFollowed()
    {
        var viewModel = new ContactRowsViewModel();
        var reused = new ContactRow { Name = "ada" };
        viewModel.Rows.Add(reused);

        viewModel.Rows.SyncBy([new ContactRow { Name = "ada" }], row => row.Name ?? string.Empty);
        var raised = Count(viewModel);

        Assert.Same(reused, viewModel.Rows[0]);

        reused.IsSelected = true;

        Assert.Equal(1, raised());
    }

    [Fact]
    public void TwoMembersOnOneSource_AreRaisedOnceEach()
    {
        var viewModel = new ContactRowsViewModel();
        var row = new ContactRow();
        viewModel.Rows.Add(row);
        var selected = 0;
        var hasSelection = 0;

        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ContactRowsViewModel.SelectedCount))
            {
                selected++;
            }

            if (args.PropertyName == nameof(ContactRowsViewModel.HasSelection))
            {
                hasSelection++;
            }
        };

        row.IsSelected = true;

        Assert.Equal(1, selected);
        Assert.Equal(1, hasSelection);
    }

    [Fact]
    public void DuplicateInstance_IsFollowedWhileItStaysInTheList()
    {
        var viewModel = new ContactRowsViewModel();
        var row = new ContactRow();
        viewModel.Rows.Add(row);
        viewModel.Rows.Add(row);
        viewModel.Rows.RemoveAt(0);
        var raised = Count(viewModel);

        row.IsSelected = true;

        Assert.Equal(1, raised());
    }

    [Fact]
    public void ItemsWithoutNotifications_AreSkipped()
    {
        var viewModel = new StringRowsViewModel();
        var raised = Count(viewModel);

        viewModel.Rows.Add("first");

        Assert.Equal(1, raised());
        Assert.Equal(1, viewModel.Count);
    }

    [Fact]
    public void DestroyedObject_StopsFollowingTheItems()
    {
        var viewModel = new ManagedRowsViewModel();
        var row = new ContactRow();
        viewModel.Rows.Add(row);
        row.IsSelected = true;
        var raised = 0;

        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ManagedRowsViewModel.SelectedCount))
            {
                raised++;
            }
        };

        viewModel.OnDestroy();
        row.IsSelected = false;

        Assert.Equal(0, raised);
    }

    private static Func<int> Count(ContactRowsViewModel viewModel)
    {
        var raised = 0;

        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ContactRowsViewModel.SelectedCount))
            {
                raised++;
            }
        };

        return () => raised;
    }

    private static Func<int> Count(StringRowsViewModel viewModel)
    {
        var raised = 0;

        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(StringRowsViewModel.Count))
            {
                raised++;
            }
        };

        return () => raised;
    }
}

/// <summary>
/// Screen with rows the user selects: the counter and the command follow both the list and the rows.
/// </summary>
public partial class ContactRowsViewModel : BindableBase
{
    public ObservableRangeCollection<ContactRow> Rows { get; } = [];

    [DependsOn(nameof(Rows))]
    public int SelectedCount => Rows.Count(row => row.IsSelected);

    [DependsOn(nameof(Rows))]
    public bool HasSelection => Rows.Any(row => row.IsSelected);

    [Command(CanExecute = nameof(HasSelection))]
    [DependsOn(nameof(Rows))]
    private void ClearSelection()
    {
        foreach (var row in Rows)
        {
            row.IsSelected = false;
        }
    }
}

/// <summary>
/// Row with its own state; the collection follows it while it is in the list.
/// </summary>
public partial class ContactRow : BindableBase
{
    [Observable]
    public partial string? Name { get; set; }

    [Observable]
    public partial bool IsSelected { get; set; }
}

/// <summary>
/// Rows that raise nothing: the collection must skip them instead of failing.
/// </summary>
public partial class StringRowsViewModel : BindableBase
{
    public ObservableRangeCollection<string> Rows { get; } = [];

    [DependsOn(nameof(Rows))]
    public int Count => Rows.Count;
}

/// <summary>
/// Managed screen: destroying it must stop the item subscriptions.
/// </summary>
public partial class ManagedRowsViewModel : ManagedObject
{
    public ObservableRangeCollection<ContactRow> Rows { get; } = [];

    [DependsOn(nameof(Rows))]
    public int SelectedCount => Rows.Count(row => row.IsSelected);
}
