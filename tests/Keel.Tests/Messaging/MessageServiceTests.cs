using System.Diagnostics.CodeAnalysis;


namespace Keel.Tests;

[Collection(KeelRuntimeSharedState.Name)]
public class MessageServiceTests
{
    private sealed class Subscriber
    {
        private readonly MessageService? _messenger;

        public Subscriber(MessageService? messenger = null)
        {
            _messenger = messenger;
        }

        public List<int> Received { get; } = [];

        public int Reached;

        public void Handle(int value) => Received.Add(value);

        public void HandleDouble(int value) => Received.Add(value * 2);

        public void Count(int value) => Reached++;

        [SuppressMessage("Performance", "CA1822:Mark members as static",
            Justification = "It subscribes an instance method, like every other handler in this test")]
        public void Throw(int value) => throw new InvalidOperationException("boom");

        public void HandleAndUnsubscribe(int value)
        {
            Received.Add(value);
            _messenger?.Unsubscribe<int>(HandleAndUnsubscribe);
        }
    }

    private static class StaticSubscriber
    {
        public static int Total;

        public static void Handle(int value) => Total += value;
    }

    [Fact]
    public void Publish_DeliversMessageToEverySubscriber()
    {
        using var messenger = new MessageService();
        var first = new Subscriber();
        var second = new Subscriber();
        messenger.Subscribe<int>(first.Handle);
        messenger.Subscribe<int>(second.HandleDouble);

        messenger.Publish(21);

        Assert.Equal(new[] { 21 }, first.Received);
        Assert.Equal(new[] { 42 }, second.Received);
    }

    [Fact]
    public void Publish_WithoutSubscribers_DoesNothing()
    {
        using var messenger = new MessageService();

        var exception = Record.Exception(() => messenger.Publish("nobody listens"));

        Assert.Null(exception);
    }

    [Fact]
    public void Unsubscribe_StopsDelivery()
    {
        using var messenger = new MessageService();
        var subscriber = new Subscriber();
        messenger.Subscribe<int>(subscriber.Handle);
        messenger.Unsubscribe<int>(subscriber.Handle);

        messenger.Publish(1);

        Assert.Empty(subscriber.Received);
    }

    [Fact]
    public void Publish_WhenHandlerUnsubscribesItself_DoesNotThrow_AndStopsDelivery()
    {
        using var messenger = new MessageService();
        var selfRemoving = new Subscriber(messenger);
        var other = new Subscriber();
        messenger.Subscribe<int>(selfRemoving.HandleAndUnsubscribe);
        messenger.Subscribe<int>(other.Handle);

        messenger.Publish(1);
        messenger.Publish(2);

        Assert.Equal(new[] { 1 }, selfRemoving.Received);
        Assert.Equal(new[] { 1, 2 }, other.Received);
    }

    [Fact]
    public void Publish_WhenHandlerThrows_StillRunsTheOthers_AndAggregatesErrors()
    {
        using var messenger = new MessageService();
        var thrower = new Subscriber();
        var counter = new Subscriber();
        messenger.Subscribe<int>(thrower.Throw);
        messenger.Subscribe<int>(counter.Count);

        var exception = Assert.Throws<AggregateException>(() => messenger.Publish(1));

        Assert.Single(exception.InnerExceptions);
        Assert.IsType<InvalidOperationException>(exception.InnerExceptions[0]);
        Assert.Equal(1, counter.Reached);
    }

    [Fact]
    public void Subscribe_WithNullHandler_Throws()
    {
        using var messenger = new MessageService();

        Assert.Throws<ArgumentNullException>(() => messenger.Subscribe<int>(null!));
        Assert.Throws<ArgumentNullException>(() => messenger.Unsubscribe<int>(null!));
    }

    [Fact]
    public void Subscribe_WithCapturingLambda_Throws()
    {
        using var messenger = new MessageService();
        var received = 0;

        var exception = Assert.Throws<ArgumentException>(
            () => messenger.Subscribe<int>(value => received += value));

        Assert.Contains("method group", exception.Message);
    }

    [Fact]
    public void Subscribe_WithStaticHandler_IsSupported()
    {
        using var messenger = new MessageService();
        StaticSubscriber.Total = 0;
        messenger.Subscribe<int>(StaticSubscriber.Handle);

        messenger.Publish(21);

        Assert.Equal(21, StaticSubscriber.Total);
    }

    [Fact]
    public void Messenger_DoesNotKeepSubscribersAlive()
    {
        using var messenger = new MessageService();
        var reference = SubscribeAndForget(messenger);

        CollectGarbage();

        Assert.False(reference.IsAlive);
    }

    [Fact]
    public void Publish_AfterSubscriberWasCollected_DoesNotThrow_AndPrunesIt()
    {
        using var messenger = new MessageService();
        SubscribeAndForget(messenger);
        CollectGarbage();

        var exception = Record.Exception(() => messenger.Publish(1));

        Assert.Null(exception);
        Assert.Null(Record.Exception(() => messenger.Publish(2)));
    }

    [Fact]
    public async Task Publish_FromBackground_ReportsSyncFailureToUnhandledError()
    {
        var reported = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var scope = RuntimeScope.With(unhandledError: exception => reported.TrySetResult(exception));
        using var messenger = new MessageService(new RecordingUiDispatcher());
        var thrower = new Subscriber();
        using var subscription = messenger.Subscribe<int>(thrower.Throw, new MessageSubscription { Weak = false });

        var thrown = await Assert.ThrowsAsync<AggregateException>(() => Task.Run(() => messenger.Publish(1)));

        Assert.Same(thrown.InnerExceptions[0], await reported.Task.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task Publish_FromBackground_ReportsAsyncFailureToUnhandledError()
    {
        var reported = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var scope = RuntimeScope.With(unhandledError: exception => reported.TrySetResult(exception));
        using var messenger = new MessageService(new RecordingUiDispatcher());
        using var subscription = messenger.Subscribe<int>(async (_, _) =>
        {
            await Task.Yield();
            throw new InvalidOperationException("boom");
        });

        var thrown = await Assert.ThrowsAsync<AggregateException>(() => Task.Run(() => messenger.Publish(1)));

        Assert.Same(thrown.InnerExceptions[0], await reported.Task.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void Publish_AfterDispose_DoesNothing()
    {
        var messenger = new MessageService();
        var subscriber = new Subscriber();
        messenger.Subscribe<int>(subscriber.Handle);
        messenger.Dispose();

        messenger.Publish(1);

        Assert.Empty(subscriber.Received);
    }

    [Fact]
    public void DeadSubscriber_DoesNotRunItsFilter()
    {
        var messenger = new MessageService();
        var (weak, probe) = SubscribeFilteredAndForget(messenger);

        CollectGarbage();
        Assert.False(weak.IsAlive);

        messenger.Publish(1);

        Assert.Equal(0, probe.Calls);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Weak, FilterProbe Probe) SubscribeFilteredAndForget(MessageService messenger)
    {
        var subscriber = new Subscriber();
        var probe = new FilterProbe();
        messenger.Subscribe<int>(
          subscriber.Handle,
          new MessageSubscription
          {
              Weak = true,
              Filter = _ =>
              {
                  probe.Calls++;
                  return true;
              },
          });

        return (new WeakReference(subscriber), probe);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference SubscribeAndForget(MessageService messenger)
    {
        var subscriber = new Subscriber();
        messenger.Subscribe<int>(subscriber.Handle);
        return new WeakReference(subscriber);
    }

    private sealed class FilterProbe
    {
        public int Calls;
    }

    private static void CollectGarbage()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }
}
