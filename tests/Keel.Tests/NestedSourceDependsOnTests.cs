using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Keel.Attributes;
using Keel.Models;

namespace Keel.Tests;

public class NestedSourceDependsOnTests
{
    [Fact]
    public void NestedSourceChangedFromOutside_NotifiesTheDependent()
    {
        var viewModel = new NestedDependentViewModel();
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        viewModel.State.Value = 1;

        Assert.Contains(nameof(NestedDependentViewModel.HasState), raised);
    }

    [Fact]
    public void NestedSourceWithAnEmptyName_NotifiesTheDependent()
    {
        var viewModel = new NestedDependentViewModel();
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        viewModel.State.RaiseEverything();

        Assert.Contains(nameof(NestedDependentViewModel.HasState), raised);
    }

    [Fact]
    public void NestedSourcesOfSeveralMembers_AreSubscribedOnce()
    {
        var viewModel = new NestedDependentViewModel();
        var raised = 0;
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(NestedDependentViewModel.Description))
            {
                raised++;
            }
        };

        viewModel.State.Value = 1;

        Assert.Equal(1, raised);
    }

    [Fact]
    public async Task BusyStateSource_NotifiesTheDependent()
    {
        var viewModel = new BusyDependentViewModel();
        var raised = new List<string?>();
        var gate = new TaskCompletionSource();
        viewModel.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        var running = viewModel.Loading.RunAsync(async () => await gate.Task);

        Assert.Contains(nameof(BusyDependentViewModel.IsIdle), raised);

        gate.SetResult();
        Assert.True(await running);

        raised.Clear();
        Assert.False(await viewModel.RunToFailureAsync());
        Assert.Contains(nameof(BusyDependentViewModel.IsIdle), raised);
    }

    [Fact]
    public void DestroyedManagedObject_StopsListeningToTheSource()
    {
        var viewModel = new ManagedNestedViewModel();
        var raised = 0;
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ManagedNestedViewModel.Doubled))
            {
                raised++;
            }
        };

        viewModel.State.Value = 1;
        Assert.Equal(1, raised);

        viewModel.OnDestroy();

        viewModel.State.Value = 2;
        Assert.Equal(1, raised);
    }

    [Fact]
    public void ManagedObjectThatSubscribesAgain_DoesNotDuplicateNotifications()
    {
        var viewModel = new ManagedNestedViewModel();
        var raised = 0;
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(ManagedNestedViewModel.Doubled))
            {
                raised++;
            }
        };

        viewModel.OnDestroy();

        // Подписка обработчика возвращает объект на источники без повторного уведомления.
        viewModel.PropertyChanged += (_, _) => { };

        viewModel.State.Value = 3;

        Assert.Equal(1, raised);
    }

    [Fact]
    public void CollectionSource_NotifiesTheDependentOnAddAndRemove()
    {
        var viewModel = new CollectionDependentViewModel();
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        viewModel.Items.Add("first");

        Assert.Contains(nameof(CollectionDependentViewModel.IsEmpty), raised);

        raised.Clear();
        viewModel.Items.Remove("first");

        Assert.Contains(nameof(CollectionDependentViewModel.IsEmpty), raised);
    }

    [Fact]
    public void RangeCollectionSource_NotifiesTheDependentOnABatch()
    {
        var viewModel = new RangeDependentViewModel();
        var raised = 0;
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(RangeDependentViewModel.IsEmpty))
            {
                raised++;
            }
        };

        viewModel.Items.ReplaceAll(["a", "b"]);

        Assert.Equal(1, raised);
    }

    [Fact]
    public void CollectionThatRaisesOnlyCollectionChanged_NotifiesTheDependent()
    {
        var viewModel = new NotifyOnlyDependentViewModel();
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        viewModel.Items.Add("first");

        Assert.Contains(nameof(NotifyOnlyDependentViewModel.IsEmpty), raised);
    }
}

/// <summary>
/// Nested source that raises <see cref="System.ComponentModel.INotifyPropertyChanged"/>: the dependent member
/// has to follow it without an explicit subscription in the view model.
/// </summary>
public sealed class NotifiableState : BindableBase
{
    private int _value;

    public int Value
    {
        get => _value;
        set => SetProperty(ref _value, value);
    }

    public void RaiseEverything() => OnPropertyChanged(string.Empty);
}

public partial class NestedDependentViewModel : BindableBase
{
    public NotifiableState State { get; } = new();

    [DependsOn(nameof(State))]
    public bool HasState => State.Value > 0;

    [DependsOn(nameof(State))]
    public string Description => "value: " + State.Value;
}

public partial class BusyDependentViewModel : BindableBase
{
    public BusyState Loading { get; } = new();

    [DependsOn(nameof(Loading))]
    public bool IsIdle => !Loading.IsBusy;

    public Task<bool> RunToFailureAsync()
    {
        return Loading.RunAsync(() => throw new InvalidOperationException("boom"));
    }
}

public partial class ManagedNestedViewModel : ManagedObject
{
    public NotifiableState State { get; } = new();

    [DependsOn(nameof(State))]
    public int Doubled => State.Value * 2;
}

public partial class CollectionDependentViewModel : BindableBase
{
    public ObservableCollection<string> Items { get; } = [];

    [DependsOn(nameof(Items))]
    public bool IsEmpty => Items.Count == 0;
}

public partial class RangeDependentViewModel : BindableBase
{
    public Keel.Collections.ObservableRangeCollection<string> Items { get; } = [];

    [DependsOn(nameof(Items))]
    public bool IsEmpty => Items.Count == 0;
}

/// <summary>
/// Коллекция, которая умеет только <see cref="INotifyCollectionChanged"/>: <c>[DependsOn]</c> обязан
/// принимать и её, иначе зависимое свойство молча не работает.
/// </summary>
public sealed class NotifyOnlyCollection<T> : IReadOnlyList<T>, INotifyCollectionChanged
{
    private readonly List<T> _items = [];

    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    public T this[int index] => _items[index];

    public int Count => _items.Count;

    public void Add(T item)
    {
        _items.Add(item);
        CollectionChanged?.Invoke(this, new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, item));
    }

    public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public partial class NotifyOnlyDependentViewModel : BindableBase
{
    public NotifyOnlyCollection<string> Items { get; } = new();

    [DependsOn(nameof(Items))]
    public bool IsEmpty => Items.Count == 0;
}
