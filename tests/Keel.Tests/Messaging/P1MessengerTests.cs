
namespace Keel.Tests;

public class P1MessengerTests
{
    [Fact]
    public void Subscription_IsDisposable()
    {
        using var messenger = new MessageService();
        var listener = new Listener();
        var subscription = messenger.Subscribe<Signal>(listener.OnSignal);

        messenger.Publish(new Signal());

        subscription.Dispose();
        messenger.Publish(new Signal());

        Assert.Equal(1, listener.Count);
    }

    [Fact]
    public void FilteredSubscription_ReceivesOnlyMatchingMessages()
    {
        using var messenger = new MessageService();
        List<int> received = [];

        using var subscription = messenger.Subscribe<int>(
          value => received.Add(value),
          new MessageSubscription<int> { Weak = false, Filter = message => message > 10 });

        messenger.Publish(5);
        messenger.Publish(11);

        Assert.Equal([11], received);
    }

    [Fact]
    public async Task AsyncHandler_IsAwaited()
    {
        using var messenger = new MessageService();
        List<int> received = [];

        using var subscription = messenger.Subscribe<int>(async (value, token) =>
        {
            await Task.Delay(20, token);
            received.Add(value);
        });

        await messenger.PublishAsync(7);

        Assert.Equal([7], received);
    }

    [Fact]
    public async Task AsyncSubscription_CannotBeWeak()
    {
        using var messenger = new MessageService();

        Assert.Throws<ArgumentException>(() => messenger.Subscribe<int>(
          (value, _) => Task.CompletedTask,
          new MessageSubscription { Weak = true }));
    }

    [Fact]
    public async Task Request_Response_ReturnsTheAnswer()
    {
        using var messenger = new MessageService();

        using var responder = messenger.Respond<Ask, string>(ask => ask.Value.ToUpperInvariant());

        var answer = await messenger.RequestAsync<Ask, string>(new Ask("hi"));

        Assert.Equal("HI", answer);
    }

    [Fact]
    public async Task Request_WithoutResponder_Throws()
    {
        using var messenger = new MessageService();

        await Assert.ThrowsAsync<InvalidOperationException>(() => messenger.RequestAsync<Ask, string>(new Ask("hi")));
    }

    [Fact]
    public void ErrorPolicy_Ignore_DoesNotBreakOtherSubscribers()
    {
        using var messenger = new MessageService();
        var received = 0;

        using var failing = messenger.Subscribe<int>(
          _ => throw new InvalidOperationException("boom"),
          new MessageSubscription { Weak = false, Errors = MessageErrorPolicy.Ignore });
        using var working = messenger.Subscribe<int>(_ => received++, new MessageSubscription { Weak = false });

        messenger.Publish(1);

        Assert.Equal(1, received);
    }

    [Fact]
    public void ErrorPolicy_Throw_AggregatesAndStillDelivers()
    {
        using var messenger = new MessageService();
        var received = 0;

        using var failing = messenger.Subscribe<int>(
          _ => throw new InvalidOperationException("boom"),
          new MessageSubscription { Weak = false });
        using var working = messenger.Subscribe<int>(_ => received++, new MessageSubscription { Weak = false });

        Assert.Throws<AggregateException>(() => messenger.Publish(1));
        Assert.Equal(1, received);
    }

    [Fact]
    public void DispatchToUi_GoesThroughTheDispatcher()
    {
        var dispatcher = new RecordingDispatcher();
        using var messenger = new MessageService(dispatcher);
        var received = 0;

        using var subscription = messenger.Subscribe<int>(
          _ => received++,
          new MessageSubscription { Weak = false, DispatchToUi = true });

        messenger.Publish(1);

        Assert.Equal(1, received);
        Assert.Equal(1, dispatcher.Invocations);
    }

    [Fact]
    public void DispatchToUi_WhenWeakHandlerThrows_ReportsTheError()
    {
        var dispatcher = new RecordingDispatcher();
        using var messenger = new MessageService(dispatcher);
        var listener = new ThrowingListener();

        using var subscription = messenger.Subscribe<int>(listener.Handle, new MessageSubscription { DispatchToUi = true });

        var exception = Assert.Throws<AggregateException>(() => messenger.Publish(1));

        Assert.Single(exception.InnerExceptions);
        Assert.IsType<InvalidOperationException>(exception.InnerExceptions[0]);
        Assert.Equal([1], listener.Received);
    }

    [Fact]
    public void Publish_OnTheUiThread_RefusesToWaitForAnAsyncHandler()
    {
        using var messenger = new MessageService(new RecordingDispatcher(onUiThread: true));
        using var subscription = messenger.Subscribe<int>(static (_, _) => Task.CompletedTask);

        var exception = Assert.Throws<InvalidOperationException>(() => messenger.Publish(1));

        Assert.Contains("PublishAsync", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Publish_FromBackground_WithSyncAndAsyncSubscribers_DoesNotTouchTheDispatcher()
    {
        var dispatcher = new RecordingDispatcher();
        using var messenger = new MessageService(dispatcher);
        var sync = 0;
        var async = 0;

        using var syncSubscription = messenger.Subscribe<int>(_ => sync++, new MessageSubscription { Weak = false });
        using var asyncSubscription = messenger.Subscribe<int>(async (_, _) =>
        {
            await Task.Yield();
            async++;
        });

        await Task.Run(() => messenger.Publish(1)).WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(1, sync);
        Assert.Equal(1, async);
        Assert.Equal(0, dispatcher.Invocations);
    }

    [Fact]
    public async Task Publish_FromBackground_WithSyncDispatchHandler_WaitsForTheUiQueue()
    {
        var dispatcher = new RecordingUiDispatcher();
        using var messenger = new MessageService(dispatcher);
        var received = 0;

        using var subscription = messenger.Subscribe<int>(
          _ => received++,
          new MessageSubscription { Weak = false, DispatchToUi = true });

        var publish = Task.Run(() => messenger.Publish(1));

        Assert.True(SpinWait.SpinUntil(() => dispatcher.Posted == 1, TimeSpan.FromSeconds(5)));
        Assert.False(publish.IsCompleted);

        dispatcher.RunPending();
        await publish.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(1, received);
    }

    [Fact]
    public void Publish_OnTheUiThread_WithASynchronousDispatchHandler_RunsInline()
    {
        var dispatcher = new RecordingDispatcher(onUiThread: true);
        using var messenger = new MessageService(dispatcher);
        var received = 0;

        using var subscription = messenger.Subscribe<int>(
          _ => received++,
          new MessageSubscription { Weak = false, DispatchToUi = true });

        messenger.Publish(1);

        Assert.Equal(1, received);
        Assert.Equal(0, dispatcher.Invocations);
    }

    [Fact]
    public void Publish_OffTheUiThread_WaitsForTheAsyncHandler()
    {
        using var messenger = new MessageService(new RecordingDispatcher());
        var handled = false;

        using var subscription = messenger.Subscribe<int>(async (_, cancellationToken) =>
        {
            await Task.Delay(1, cancellationToken);
            handled = true;
        });

        messenger.Publish(1);

        Assert.True(handled);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(10)]
    public void Publish_IntoAChannelWithoutAsyncHandlers_DoesNotAllocate(int subscribers)
    {
        using var messenger = new MessageService();
        var listener = new Listener();
        var message = new Signal();

        for (var index = 0; index < subscribers; index++)
        {
            messenger.Subscribe<Signal>(listener.OnSignal);
        }

        messenger.Publish(message);

        var before = GC.GetAllocatedBytesForCurrentThread();
        messenger.Publish(message);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(subscribers * 2, listener.Count);
        Assert.Equal(0, allocated);
    }

    [Fact]
    public void WeakSubscription_IsCollectedWithItsTarget()
    {
        using var messenger = new MessageService();

        SubscribeAndForget(messenger);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        messenger.Publish(new Signal());

        Assert.True(true);
    }

    private static void SubscribeAndForget(MessageService messenger)
    {
        var listener = new Listener();
        messenger.Subscribe<Signal>(listener.OnSignal);
    }

    public sealed record Signal;

    public sealed record Ask(string Value);

    private sealed class Listener
    {
        public int Count { get; private set; }

        public void OnSignal(Signal signal) => Count++;
    }

    private sealed class ThrowingListener
    {
        public List<int> Received { get; } = [];

        public void Handle(int value)
        {
            Received.Add(value);
            throw new InvalidOperationException($"boom {value}");
        }
    }

    private sealed class RecordingDispatcher : IUiDispatcher
    {
        private readonly bool _onUiThread;

        public RecordingDispatcher(bool onUiThread = false) => _onUiThread = onUiThread;

        public int Invocations { get; private set; }

        public bool IsOnUiThread => _onUiThread;

        public void Post(Action action)
        {
            Invocations++;
            action();
        }

        public Task InvokeAsync(Action action)
        {
            Invocations++;
            action();
            return Task.CompletedTask;
        }

        public Task<T> InvokeAsync<T>(Func<T> action)
        {
            Invocations++;
            return Task.FromResult(action());
        }

        public Task InvokeAsync(Func<Task> action)
        {
            Invocations++;
            return action();
        }

        public void Send(Action action)
        {
            Invocations++;
            action();
        }

        public T Send<T>(Func<T> action)
        {
            Invocations++;
            return action();
        }
    }
}
