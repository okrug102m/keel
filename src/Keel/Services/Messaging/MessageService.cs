namespace Keel.Services.Messaging;

/// <summary>
/// Publish/subscribe channel. Synchronous subscribers are held weakly by default, so a view model that
/// forgot to unsubscribe can still be collected and dead subscriptions are pruned on the next publish;
/// asynchronous and strong subscriptions are held explicitly and must be disposed.
/// </summary>
/// <remarks>
/// Every message type gets its own channel with a ready array of subscribers, so a publish does not
/// allocate, does not box a value type and, while no handler is asynchronous or needs the UI thread,
/// does not touch the state machine of a task at all.
/// <para>
/// <see cref="Publish{T}"/> runs synchronous handlers inline; it refuses a channel with an asynchronous
/// handler on the UI thread and otherwise waits only on the calling background thread. Asynchronous handlers
/// and <c>DispatchToUi</c> handlers are awaited with <c>ConfigureAwait(false)</c>, so the UI is never blocked by
/// a background publish. <see cref="PublishAsync{T}"/> never blocks the caller.
/// </para>
/// </remarks>
public sealed class MessageService : IMessengerService, IApplicationMessenger
{
    private static readonly MessageSubscription DefaultOptions = new();
    private static readonly MessageSubscription StrongOptions = new() { Weak = false };

    private readonly object _gate = new();
    private readonly IUiDispatcher _dispatcher;
    private readonly Dictionary<Type, object> _channels = new();
    private readonly MessageResponders _responders = new();

    /// <summary>
    /// Creates a channel that runs UI-dispatched handlers inline.
    /// </summary>
    public MessageService()
      : this(new ImmediateUiDispatcher())
    {
    }

    /// <summary>
    /// Creates a channel that marshals <see cref="Keel.Models.Messaging.MessageSubscription.DispatchToUi"/> handlers through
    /// <paramref name="dispatcher"/>.
    /// </summary>
    public MessageService(IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);

        _dispatcher = dispatcher;
    }

    /// <inheritdoc />
    public IDisposable Subscribe<T>(Action<T> handler) => Subscribe(handler, DefaultOptions);

    /// <inheritdoc />
    public IDisposable Subscribe<T>(Action<T> handler, MessageSubscription options)
    {
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentNullException.ThrowIfNull(options);

        var filter = options.Filter;
        var typed = filter is null ? null : new Func<T, bool>(message => filter(message!));

        return Add(typeof(T), Create(handler, options.Weak, typed, options.DispatchToUi, options.Errors));
    }

    /// <inheritdoc />
    public IDisposable Subscribe<T>(Action<T> handler, MessageSubscription<T> options)
    {
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentNullException.ThrowIfNull(options);

        return Add(typeof(T), Create(handler, options.Weak, options.Filter, options.DispatchToUi, options.Errors));
    }

    /// <inheritdoc />
    public IDisposable Subscribe<T>(Func<T, CancellationToken, Task> handler, MessageSubscription? options = null)
    {
        ArgumentNullException.ThrowIfNull(handler);

        options ??= StrongOptions;

        if (options.Weak)
        {
            throw new ArgumentException(
              "An asynchronous handler cannot be held weakly: the state it awaits would be collected. " +
              "Pass MessageSubscription { Weak = false } and dispose the subscription.",
              nameof(options));
        }

        var filter = options.Filter;
        var typed = filter is null ? null : new Func<T, bool>(message => filter(message!));

        return Add(typeof(T), new AsyncSubscription<T>(handler, typed, options.DispatchToUi, options.Errors));
    }

    /// <inheritdoc />
    public void Unsubscribe<T>(Action<T> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        lock (_gate)
        {
            if (!_channels.TryGetValue(typeof(T), out var boxed))
            {
                return;
            }

            var channel = (MessageChannel<T>)boxed;
            channel.RemoveHandler(handler);

            if (channel.Count == 0)
            {
                _channels.Remove(typeof(T));
            }
        }
    }

    /// <inheritdoc />
    /// <remarks>
    /// A wait that happens on the UI thread would block the very thread the handlers resume on, so such a
    /// channel is refused instead of freezing the caller; that case is published through
    /// <see cref="PublishAsync{T}"/>.
    /// </remarks>
    public void Publish<T>(T message)
    {
        var (channel, snapshot, needsAsync) = Acquire<T>();

        if (channel is null)
        {
            return;
        }

        if (!needsAsync)
        {
            try
            {
                DeliverSynchronously(channel, snapshot, message, CancellationToken.None);
            }
            catch (Exception exception)
            {
                ReportFailure(exception);
                throw;
            }

            return;
        }

        if (_dispatcher.IsOnUiThread)
        {
            throw new InvalidOperationException(
              $"The channel of '{typeof(T)}' has an asynchronous subscriber, so publishing it on the UI thread "
              + "would wait for a continuation that needs that same thread. Publish it with PublishAsync instead.");
        }

        try
        {
            DeliverAsynchronously(channel, snapshot, message, CancellationToken.None).GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            ReportFailure(exception);
            throw;
        }
    }

    /// <inheritdoc />
    public Task PublishAsync<T>(T message, CancellationToken cancellationToken = default)
    {
        var (channel, snapshot, needsAsync) = Acquire<T>();

        if (channel is null)
        {
            return Task.CompletedTask;
        }

        if (needsAsync)
        {
            return DeliverAsynchronously(channel, snapshot, message, cancellationToken);
        }

        try
        {
            DeliverSynchronously(channel, snapshot, message, cancellationToken);
            return Task.CompletedTask;
        }
        catch (Exception exception)
        {
            return Task.FromException(exception);
        }
    }

    /// <inheritdoc />
    public IDisposable Respond<TRequest, TResponse>(Func<TRequest, TResponse> responder) =>
      _responders.Respond(responder);

    /// <inheritdoc />
    public Task<TResponse> RequestAsync<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken = default) =>
      _responders.RequestAsync<TRequest, TResponse>(request, cancellationToken);

    /// <inheritdoc />
    public void Dispose()
    {
        GC.SuppressFinalize(this);

        lock (_gate)
        {
            _channels.Clear();
        }

        _responders.Clear();
    }

    private static Subscription<T> Create<T>(
      Action<T> handler,
      bool weak,
      Func<T, bool>? filter,
      bool dispatchToUi,
      MessageErrorPolicy errors)
    {
        return weak
          ? WeakActionSubscription<T>.Create(handler, filter, dispatchToUi, errors)
          : new ActionSubscription<T>(handler, filter, dispatchToUi, errors);
    }

    /// <summary>
    /// Takes the channel and its snapshot under the shared lock: the snapshot and the "UI thread needed"
    /// and "has async handlers" flags are read together, so the delivery decision cannot go stale.
    /// </summary>
    private (MessageChannel<T>? Channel, Subscription<T>[] Snapshot, bool NeedsAsync) Acquire<T>()
    {
        lock (_gate)
        {
            if (!_channels.TryGetValue(typeof(T), out var boxed))
            {
                return (null, [], false);
            }

            var channel = (MessageChannel<T>)boxed;

            return (channel, channel.Snapshot, channel.HasAsync || (channel.HasDispatch && !_dispatcher.IsOnUiThread));
        }
    }

    /// <summary>
    /// Delivers the message on the calling thread: no tasks, no boxing. Usable when no
    /// handler of the channel is asynchronous or needs the UI thread.
    /// </summary>
    private void DeliverSynchronously<T>(
      MessageChannel<T> channel,
      Subscription<T>[] snapshot,
      T message,
      CancellationToken cancellationToken)
    {
        List<Exception>? errors = null;
        List<Subscription<T>>? dead = null;

        foreach (var subscription in snapshot)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!subscription.IsAlive)
            {
                (dead ??= []).Add(subscription);

                continue;
            }

            if (!subscription.Passes(message))
            {
                continue;
            }

            try
            {
                if (!subscription.Invoke(message, cancellationToken))
                {
                    (dead ??= []).Add(subscription);
                }
            }
            catch (Exception exception) when (subscription.Errors == MessageErrorPolicy.Ignore)
            {
                _ = exception;
            }
            catch (Exception exception)
            {
                (errors ??= []).Add(exception);
            }
        }

        if (dead is not null)
        {
            Collect(channel, dead);
        }

        if (errors is not null)
        {
            throw new AggregateException(ErrorMessages.HandlersFailed, errors);
        }
    }

    private async Task DeliverAsynchronously<T>(
      MessageChannel<T> channel,
      Subscription<T>[] snapshot,
      T message,
      CancellationToken cancellationToken)
    {
        List<Exception>? errors = null;
        List<Subscription<T>>? dead = null;

        foreach (var subscription in snapshot)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!subscription.IsAlive)
            {
                (dead ??= []).Add(subscription);

                continue;
            }

            if (!subscription.Passes(message))
            {
                continue;
            }

            try
            {
                var alive = await subscription.InvokeAsync(message, _dispatcher, cancellationToken).ConfigureAwait(false);

                if (!alive)
                {
                    (dead ??= []).Add(subscription);
                }
            }
            catch (Exception exception) when (subscription.Errors == MessageErrorPolicy.Ignore)
            {
                _ = exception;
            }
            catch (Exception exception)
            {
                (errors ??= []).Add(exception);
            }
        }

        if (dead is not null)
        {
            Collect(channel, dead);
        }

        if (errors is not null)
        {
            throw new AggregateException(ErrorMessages.HandlersFailed, errors);
        }
    }

    /// <summary>
    /// Sends handler failures to <see cref="KeelRuntime.UnhandledError"/> before <see cref="Publish{T}"/>
    /// rethrows them: a background publish has no caller that necessarily observes the exception.
    /// </summary>
    private static void ReportFailure(Exception exception)
    {
        var receiver = KeelRuntime.UnhandledError;

        if (receiver is null)
        {
            return;
        }

        IEnumerable<Exception> errors = exception is AggregateException aggregate
          ? aggregate.InnerExceptions
          : [exception];

        foreach (var error in errors)
        {
            try
            {
                receiver(error);
            }
            catch (Exception)
            {
                // The error receiver must not replace the original failure.
            }
        }
    }

    private Unsubscriber Add<T>(Type type, Subscription<T> subscription)
    {
        lock (_gate)
        {
            if (!_channels.TryGetValue(type, out var boxed))
            {
                boxed = new MessageChannel<T>();
                _channels.Add(type, boxed);
            }

            ((MessageChannel<T>)boxed).Add(subscription);
        }

        return new Unsubscriber(() => Remove(type, subscription));
    }

    private void Remove<T>(Type type, Subscription<T> subscription)
    {
        lock (_gate)
        {
            if (!_channels.TryGetValue(type, out var boxed))
            {
                return;
            }

            var channel = (MessageChannel<T>)boxed;
            channel.Remove(subscription);

            if (channel.Count == 0)
            {
                _channels.Remove(type);
            }
        }
    }

    private void Collect<T>(MessageChannel<T> channel, List<Subscription<T>> collected)
    {
        lock (_gate)
        {
            channel.RemoveRange(collected);

            if (channel.Count == 0)
            {
                _channels.Remove(typeof(T));
            }
        }
    }
}
