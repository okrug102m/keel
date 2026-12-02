using System.Collections.Specialized;

namespace Keel.Tests;

public class P1PrimitivesTests
{
    [Fact]
    public void DisposableBag_DisposesInReverseOrder()
    {
        List<int> order = [];
        var bag = new DisposableBag();

        bag.Add(new ActionDisposable(() => order.Add(1)));
        bag.Add(new ActionDisposable(() => order.Add(2)));
        bag.Dispose();
        bag.Dispose();

        Assert.Equal([2, 1], order);
    }

    [Fact]
    public void DisposableBag_AfterDispose_RejectsNewItems()
    {
        var bag = new DisposableBag();
        bag.Dispose();

        Assert.Throws<ObjectDisposedException>(() => bag.Add(new ActionDisposable(() => { })));
    }

    [Fact]
    public void Debouncer_RunsTheLastActionOnly()
    {
        var runs = 0;
        var time = new ManualTimeProvider();
        using var debouncer = new Debouncer(time);

        debouncer.Debounce(TimeSpan.FromMilliseconds(300), () => runs++);
        time.Advance(TimeSpan.FromMilliseconds(200));

        debouncer.Debounce(TimeSpan.FromMilliseconds(300), () => runs += 10);
        time.Advance(TimeSpan.FromMilliseconds(250));

        Assert.Equal(0, runs);

        time.Advance(TimeSpan.FromMilliseconds(60));
        time.Advance(TimeSpan.FromSeconds(5));

        Assert.Equal(10, runs);
    }

    [Fact]
    public void Debouncer_Cancel_DropsThePendingAction()
    {
        var runs = 0;
        var time = new ManualTimeProvider();
        using var debouncer = new Debouncer(time);

        debouncer.Debounce(TimeSpan.FromMilliseconds(20), () => runs++);
        debouncer.Cancel();
        time.Advance(TimeSpan.FromSeconds(5));

        Assert.Equal(0, runs);
    }

    [Fact]
    public void Throttler_RunsOncePerInterval()
    {
        var runs = 0;
        var time = new ManualTimeProvider();
        var throttler = new Throttler(time);

        Assert.True(throttler.Throttle(TimeSpan.FromMilliseconds(80), () => runs++));
        Assert.False(throttler.Throttle(TimeSpan.FromMilliseconds(80), () => runs++));

        time.Advance(TimeSpan.FromMilliseconds(82));

        Assert.True(throttler.Throttle(TimeSpan.FromMilliseconds(80), () => runs++));
        Assert.Equal(2, runs);
    }

    [Fact]
    public void ObservableRangeCollection_AddRange_RaisesOneReset()
    {
        var collection = new ObservableRangeCollection<int>();
        var actions = Record(collection);

        collection.AddRange([1, 2, 3]);

        Assert.Equal([1, 2, 3], collection);
        Assert.Single(actions);
    }

    [Fact]
    public void ObservableRangeCollection_ReplaceAll_RaisesOneReset()
    {
        var collection = new ObservableRangeCollection<int> { 1 };
        var actions = Record(collection);

        collection.ReplaceAll([7, 8]);

        Assert.Equal([7, 8], collection);
        Assert.Single(actions);
    }

    [Fact]
    public void ObservableRangeCollection_ApplySort_OrdersInPlace()
    {
        var collection = new ObservableRangeCollection<int> { 3, 1, 2 };
        var actions = Record(collection);

        collection.ApplySort(Comparer<int>.Default);

        Assert.Equal([1, 2, 3], collection);
        Assert.Single(actions);
    }

    [Fact]
    public void ObservableRangeCollection_RemoveAll_RemovesEveryMatch()
    {
        var collection = new ObservableRangeCollection<int> { 1, 2, 3, 4 };

        var removed = collection.RemoveAll(value => value % 2 == 0);

        Assert.Equal(2, removed);
        Assert.Equal([1, 3], collection);
    }

    [Fact]
    public void ObservableRangeCollection_RemoveAll_CompactsTheFrontHalfWithOneReset()
    {
        var collection = new ObservableRangeCollection<int>();
        collection.ReplaceAll(Enumerable.Range(0, 1_000));
        var actions = Record(collection);

        var removed = collection.RemoveAll(value => value < 500);

        Assert.Equal(500, removed);
        Assert.Equal(Enumerable.Range(500, 500), collection);
        Assert.Single(actions);
    }

    [Fact]
    public async Task BusyState_TracksBusyAndError()
    {
        var busy = new BusyState();
        var gate = new TaskCompletionSource();

        var running = busy.RunAsync(async () => await gate.Task);

        Assert.True(busy.IsBusy);

        gate.SetResult();
        Assert.True(await running);
        Assert.False(busy.IsBusy);
        Assert.Null(busy.Error);

        Assert.False(await busy.RunAsync(() => throw new InvalidOperationException("boom")));
        Assert.Equal("boom", busy.Error);
        Assert.IsType<InvalidOperationException>(busy.Exception);
        Assert.False(busy.IsBusy);
    }

    [Fact]
    public async Task BusyState_CancellationIsNotAnError()
    {
        var busy = new BusyState();
        using var cancellation = new CancellationTokenSource();

        await cancellation.CancelAsync();

        Assert.False(await busy.RunAsync(token => Task.Delay(Timeout.Infinite, token), cancellation.Token));
        Assert.Null(busy.Error);
        Assert.False(busy.IsBusy);
    }

    private static List<NotifyCollectionChangedAction> Record<T>(ObservableRangeCollection<T> collection)
    {
        List<NotifyCollectionChangedAction> actions = [];
        collection.CollectionChanged += (_, args) =>
        {
            if (args.Action != NotifyCollectionChangedAction.Reset)
            {
                actions.Add(args.Action);
            }
            else
            {
                actions.Add(NotifyCollectionChangedAction.Reset);
            }
        };

        return actions;
    }

    private sealed class ActionDisposable : IDisposable
    {
        private readonly Action _dispose;

        public ActionDisposable(Action dispose)
        {
            _dispose = dispose;
        }

        public void Dispose() => _dispose();
    }
}
