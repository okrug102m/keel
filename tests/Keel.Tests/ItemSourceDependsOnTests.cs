using System.Collections.ObjectModel;
using Keel.Attributes;
using Keel.Models;

namespace Keel.Tests;

/// <summary>
/// <c>[DependsOn(Items = true)]</c>: a member computed over the state of the rows follows a change of an item's
/// own property, which the collection itself does not report.
/// </summary>
public class ItemSourceDependsOnTests
{
    [Fact]
    public void ChangedItem_NotifiesTheDependent()
    {
        var viewModel = new ItemWatchingViewModel();
        var row = new SelectableRow();
        viewModel.Rows.Add(row);

        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        row.IsSelected = true;

        Assert.Contains(nameof(ItemWatchingViewModel.SelectedCount), raised);
    }

    [Fact]
    public void ChangedItem_RaisesTheDependentOnce()
    {
        var viewModel = new ItemWatchingViewModel();
        var row = new SelectableRow();
        viewModel.Rows.Add(row);

        var raised = 0;
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ItemWatchingViewModel.SelectedCount))
            {
                raised++;
            }
        };

        row.IsSelected = true;

        Assert.Equal(1, raised);
    }

    [Fact]
    public void RemovedItem_StopsNotifyingTheDependent()
    {
        var viewModel = new ItemWatchingViewModel();
        var row = new SelectableRow();
        viewModel.Rows.Add(row);
        viewModel.Rows.Remove(row);

        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        row.IsSelected = true;

        Assert.DoesNotContain(nameof(ItemWatchingViewModel.SelectedCount), raised);
    }

    [Fact]
    public void ItemsAddedAfterAReset_AreWatched()
    {
        var viewModel = new ItemWatchingViewModel();
        viewModel.Rows.Add(new SelectableRow());

        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        viewModel.Rows.Clear();
        var fresh = new SelectableRow();
        viewModel.Rows.Add(fresh);
        raised.Clear();

        fresh.IsSelected = true;

        Assert.Contains(nameof(ItemWatchingViewModel.SelectedCount), raised);
    }

    [Fact]
    public void DestroyedManagedObject_StopsListeningToItems()
    {
        var viewModel = new ManagedItemWatchingViewModel();
        var row = new SelectableRow();
        viewModel.Rows.Add(row);

        var raised = 0;
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ManagedItemWatchingViewModel.SelectedCount))
            {
                raised++;
            }
        };

        row.IsSelected = true;
        Assert.Equal(1, raised);

        viewModel.OnDestroy();

        row.IsSelected = false;
        Assert.Equal(1, raised);
    }

    [Fact]
    public void CollectionSourceWithoutItems_DoesNotNotifyOnAnItemChange()
    {
        var viewModel = new CollectionOnlyViewModel();
        var row = new SelectableRow();
        viewModel.Rows.Add(row);

        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        row.IsSelected = true;

        Assert.DoesNotContain(nameof(CollectionOnlyViewModel.SelectedCount), raised);
    }
}

/// <summary>
/// Одна строка списка с выбираемым состоянием: уведомляет только о своих свойствах.
/// </summary>
public sealed class SelectableRow : BindableBase
{
    private bool _isSelected;

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }
}

public partial class ItemWatchingViewModel : BindableBase
{
    public ObservableCollection<SelectableRow> Rows { get; } = [];

    [DependsOn(nameof(Rows), Items = true)]
    public int SelectedCount => Rows.Count(row => row.IsSelected);
}

public partial class ManagedItemWatchingViewModel : ManagedObject
{
    public ObservableCollection<SelectableRow> Rows { get; } = [];

    [DependsOn(nameof(Rows), Items = true)]
    public int SelectedCount => Rows.Count(row => row.IsSelected);
}

public partial class CollectionOnlyViewModel : BindableBase
{
    public ObservableCollection<SelectableRow> Rows { get; } = [];

    [DependsOn(nameof(Rows))]
    public int SelectedCount => Rows.Count(row => row.IsSelected);
}
