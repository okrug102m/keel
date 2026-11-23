using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Keel.Abstractions;
using Keel.Diagnostics;

using Keel.Models;

namespace Keel.Services;

/// <summary>
/// Publish/subscribe channel. Synchronous subscribers are held weakly by default, so a view model that
/// forgot to unsubscribe can still be collected and dead subscriptions are pruned on the next publish;
/// asynchronous and strong subscriptions are held explicitly and must be disposed.
/// </summary>
/// <remarks>
/// Every message type gets its own channel with a ready array of subscribers, so a publish does not
/// allocate, does not box a value type and, while no handler is asynchronous or needs the UI thread,
/// does not touch the state machine of a task at all.
/// </remarks>
public sealed class MessageService : IMessengerService, IApplicationMessenger
{
    private static readonly MessageSubscription DefaultOptions = new();
    private static readonly MessageSubscription StrongOptions = new() { Weak = false };

    // The closure type is checked once: a lambda that captured state always has the same type.
    private static readonly ConcurrentDictionary<Type, bool> ClosureTypes = new();

    private readonly object _gate = new();
    private readonly IUiDispatcher _dispatcher;
    private readonly Dictionary<Type, object> _channels = new();
    private readonly Dictionary<(Type Request, Type Response), List<object>> _responders = new();

    /// <summary>
    /// Creates a channel that runs UI-dispatched handlers inline.
    /// </summary>
    public MessageService()
      : this(new ImmediateUiDispatcher())
    {
    }

    /// <summary>
    /// Creates a channel that marshals <see cref="MessageSubscription.DispatchToUi"/> handlers through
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

            var channel = (Channel<T>)boxed;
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
            DeliverSynchronously(channel, snapshot, message, CancellationToken.None);
            return;
        }

        if (_dispatcher.IsOnUiThread)
        {
            throw new InvalidOperationException(
              $"The channel of '{typeof(T)}' has an asynchronous subscriber, so publishing it on the UI thread "
              + "would wait for a continuation that needs that same thread. Publish it with PublishAsync instead.");
        }

        DeliverAsynchronously(channel, snapshot, message, CancellationToken.None).GetAwaiter().GetResult();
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
    public IDisposable Respond<TRequest, TResponse>(Func<TRequest, TResponse> responder)
    {
        ArgumentNullException.ThrowIfNull(responder);

        var key = (typeof(TRequest), typeof(TResponse));
        object entry = responder;

        lock (_gate)
        {
            if (!_responders.TryGetValue(key, out var list))
            {
                list = [];
                _responders.Add(key, list);
            }

            list.Add(entry);
        }

        return new Unsubscriber(() =>
        {
            lock (_gate)
            {
                if (_responders.TryGetValue(key, out var list))
                {
                    list.Remove(entry);

                    if (list.Count == 0)
                    {
                        _responders.Remove(key);
                    }
                }
            }
        });
    }

    /// <inheritdoc />
    public Task<TResponse> RequestAsync<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken = default)
    {
        Func<TRequest, TResponse>? responder;

        lock (_gate)
        {
            responder = _responders.TryGetValue((typeof(TRequest), typeof(TResponse)), out var list) && list.Count > 0
              ? list[^1] as Func<TRequest, TResponse>
              : null;
        }

        if (responder is null)
        {
            throw new InvalidOperationException(
              $"No responder is registered for {typeof(TRequest).Name} -> {typeof(TResponse).Name}.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        // A responder is synchronous, but the API is task based: a throwing responder must surface as a
        // faulted task, not as a synchronous exception the caller cannot await.
        try
        {
            return Task.FromResult(responder(request));
        }
        catch (Exception exception)
        {
            return Task.FromException<TResponse>(exception);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        GC.SuppressFinalize(this);

        lock (_gate)
        {
            _channels.Clear();
            _responders.Clear();
        }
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
    private (Channel<T>? Channel, Subscription<T>[] Snapshot, bool NeedsAsync) Acquire<T>()
    {
        lock (_gate)
        {
            if (!_channels.TryGetValue(typeof(T), out var boxed))
            {
                return (null, [], false);
            }

            var channel = (Channel<T>)boxed;

            return (channel, channel.Snapshot, channel.HasAsync || (channel.HasDispatch && !_dispatcher.IsOnUiThread));
        }
    }

    /// <summary>
    /// Delivers the message on the calling thread: no tasks, no boxing. Usable when no
    /// handler of the channel is asynchronous or needs the UI thread.
    /// </summary>
    private void DeliverSynchronously<T>(
      Channel<T> channel,
      Subscription<T>[] snapshot,
      T message,
      CancellationToken cancellationToken)
    {
        List<Exception>? errors = null;
        List<Subscription<T>>? dead = null;

        foreach (var subscription in snapshot)
        {
            cancellationToken.ThrowIfCancellationRequested();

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
      Channel<T> channel,
      Subscription<T>[] snapshot,
      T message,
      CancellationToken cancellationToken)
    {
        List<Exception>? errors = null;
        List<Subscription<T>>? dead = null;

        foreach (var subscription in snapshot)
        {
            cancellationToken.ThrowIfCancellationRequested();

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

    private Unsubscriber Add<T>(Type type, Subscription<T> subscription)
    {
        lock (_gate)
        {
            if (!_channels.TryGetValue(type, out var boxed))
            {
                boxed = new Channel<T>();
                _channels.Add(type, boxed);
            }

            ((Channel<T>)boxed).Add(subscription);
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

            var channel = (Channel<T>)boxed;
            channel.Remove(subscription);

            if (channel.Count == 0)
            {
                _channels.Remove(type);
            }
        }
    }

    private void Collect<T>(Channel<T> channel, List<Subscription<T>> collected)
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

    private sealed class Unsubscriber : IDisposable
    {
        private Action? _dispose;

        public Unsubscriber(Action dispose)
        {
            _dispose = dispose;
        }

        public void Dispose()
        {
            var dispose = Interlocked.Exchange(ref _dispose, null);

            dispose?.Invoke();
        }
    }

    /// <summary>
    /// The channel of one message type: the subscriptions themselves and a ready array for publishing,
    /// rebuilt only when a handler is added or removed, not for every message.
    /// </summary>
    private sealed class Channel<T>
    {
        private readonly List<Subscription<T>> _items = [];

        private Subscription<T>[] _snapshot = [];

        public int Count => _items.Count;

        public bool HasAsync { get; private set; }

        public bool HasDispatch { get; private set; }

        public Subscription<T>[] Snapshot => _snapshot;

        public void Add(Subscription<T> subscription)
        {
            _items.Add(subscription);
            Rebuild();
        }

        public void Remove(Subscription<T> subscription)
        {
            if (_items.Remove(subscription))
            {
                Rebuild();
            }
        }

        public void RemoveRange(List<Subscription<T>> subscriptions)
        {
            foreach (var subscription in subscriptions)
            {
                _items.Remove(subscription);
            }

            Rebuild();
        }

        public void RemoveHandler(Delegate handler)
        {
            if (_items.RemoveAll(subscription => subscription.Matches(handler)) > 0)
            {
                Rebuild();
            }
        }

        private void Rebuild()
        {
            _snapshot = _items.Count == 0 ? [] : _items.ToArray();

            var hasAsync = false;
            var hasDispatch = false;

            foreach (var subscription in _items)
            {
                hasAsync |= subscription.Async;
                hasDispatch |= subscription.DispatchToUi;
            }

            HasAsync = hasAsync;
            HasDispatch = hasDispatch;
        }
    }

    private abstract class Subscription<T>
    {
        protected Subscription(Func<T, bool>? filter, bool dispatchToUi, MessageErrorPolicy errors)
        {
            Filter = filter;
            DispatchToUi = dispatchToUi;
            Errors = errors;
        }

        public Func<T, bool>? Filter { get; }

        public bool DispatchToUi { get; }

        public MessageErrorPolicy Errors { get; }

        public virtual bool Async => false;

        public abstract bool Matches(Delegate handler);

        public bool Passes(T message) => Filter is null || Filter(message);

        /// <summary>
        /// Delivers the message on the calling thread; <c>false</c> means the target is gone.
        /// </summary>
        public abstract bool Invoke(T message, CancellationToken cancellationToken);

        /// <summary>
        /// Delivers the message, marshalling to the UI thread when asked; <c>false</c> means the target is gone.
        /// </summary>
        public virtual Task<bool> InvokeAsync(T message, IUiDispatcher dispatcher, CancellationToken cancellationToken)
        {
            if (DispatchToUi && !dispatcher.IsOnUiThread)
            {
                return DispatchAsync(message, dispatcher, cancellationToken);
            }

            return Task.FromResult(Invoke(message, cancellationToken));
        }

        private async Task<bool> DispatchAsync(T message, IUiDispatcher dispatcher, CancellationToken cancellationToken)
        {
            return await dispatcher
              .InvokeAsync(() =>
              {
                  cancellationToken.ThrowIfCancellationRequested();
                  return Invoke(message, cancellationToken);
              })
              .ConfigureAwait(false);
        }
    }

    private sealed class ActionSubscription<T> : Subscription<T>
    {
        private readonly Action<T> _handler;

        public ActionSubscription(Action<T> handler, Func<T, bool>? filter, bool dispatchToUi, MessageErrorPolicy errors)
          : base(filter, dispatchToUi, errors)
        {
            _handler = handler;
        }

        public override bool Matches(Delegate handler) => handler.Equals(_handler);

        public override bool Invoke(T message, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            _handler(message);
            return true;
        }
    }

    private sealed class AsyncSubscription<T> : Subscription<T>
    {
        private readonly Func<T, CancellationToken, Task> _handler;

        public AsyncSubscription(
          Func<T, CancellationToken, Task> handler,
          Func<T, bool>? filter,
          bool dispatchToUi,
          MessageErrorPolicy errors)
          : base(filter, dispatchToUi, errors)
        {
            _handler = handler;
        }

        public override bool Async => true;

        public override bool Matches(Delegate handler) => handler.Equals(_handler);

        public override bool Invoke(T message, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException(ErrorMessages.AsyncSubscriptionNeedsInvokeAsync);
        }

        public override Task<bool> InvokeAsync(T message, IUiDispatcher dispatcher, CancellationToken cancellationToken)
        {
            if (DispatchToUi && !dispatcher.IsOnUiThread)
            {
                return DispatchAsync(message, dispatcher, cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();

            return Complete(_handler(message, cancellationToken));
        }

        private async Task<bool> DispatchAsync(T message, IUiDispatcher dispatcher, CancellationToken cancellationToken)
        {
            await dispatcher.InvokeAsync(() => Run(message, cancellationToken)).ConfigureAwait(false);
            return true;
        }

        private Task Run(T message, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return _handler(message, cancellationToken);
        }

        private static async Task<bool> Complete(Task task)
        {
            await task.ConfigureAwait(false);
            return true;
        }
    }

    private sealed class WeakActionSubscription<T> : Subscription<T>
    {
        // Expression.Compile is the fast path but it needs dynamic code; under NativeAOT the delegate is
        // created from the method info instead, which is slower but supported.
        private static readonly bool CanCompile = RuntimeFeature.IsDynamicCodeSupported;

        private readonly WeakReference? _target;
        private readonly MethodInfo _method;
        private readonly Action<object?, T>? _invoker;

        private WeakActionSubscription(
          WeakReference? target,
          MethodInfo method,
          Action<object?, T>? invoker,
          Func<T, bool>? filter,
          bool dispatchToUi,
          MessageErrorPolicy errors)
          : base(filter, dispatchToUi, errors)
        {
            _target = target;
            _method = method;
            _invoker = invoker;
        }

        public static WeakActionSubscription<T> Create(
          Action<T> handler,
          Func<T, bool>? filter,
          bool dispatchToUi,
          MessageErrorPolicy errors)
        {
            var method = handler.Method;
            var target = handler.Target;

            if (target is null)
            {
                return new WeakActionSubscription<T>(
                  null, method, CreateInvoker(method, isStatic: true), filter, dispatchToUi, errors);
            }

            if (IsCapturingClosure(target))
            {
                throw new ArgumentException(
                  "The handler captures state in a closure, so the subscription would be collected immediately " +
                  "and silently stop receiving messages. Subscribe with a method group instead, " +
                  "for example: messenger.Subscribe<T>(this.OnMessage).",
                  nameof(handler));
            }

            return new WeakActionSubscription<T>(
              new WeakReference(target), method, CreateInvoker(method, isStatic: false), filter, dispatchToUi, errors);
        }

        public override bool Matches(Delegate handler)
        {
            if (handler.Method != _method)
            {
                return false;
            }

            return _target is null
              ? handler.Target is null
              : ReferenceEquals(_target.Target, handler.Target);
        }

        public override bool Invoke(T message, CancellationToken cancellationToken)
        {
            var instance = _target?.Target;

            if (_target is not null && instance is null)
            {
                return false;
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (_invoker is not null)
            {
                _invoker(instance, message);
                return true;
            }

            _method.CreateDelegate<Action<T>>(_target is null ? null : instance)(message);
            return true;
        }

        [UnconditionalSuppressMessage(
          "Trimming",
          "IL2070",
          Justification = "The type is the compiler-generated closure of the handler; it is rooted together with the method that created it.")]
        private static bool IsCapturingClosure(object target) =>
          ClosureTypes.GetOrAdd(target.GetType(), static type =>
            type.IsDefined(typeof(CompilerGeneratedAttribute), false)
            && type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Length > 0);

        private static Action<object?, T>? CreateInvoker(MethodInfo method, bool isStatic)
        {
            return CanCompile ? Compile(method, isStatic) : null;
        }

        private static Action<object?, T> Compile(MethodInfo method, bool isStatic)
        {
            var targetParameter = Expression.Parameter(typeof(object), "target");
            var messageParameter = Expression.Parameter(typeof(T), "message");
            var instance = isStatic ? null : Expression.Convert(targetParameter, method.DeclaringType!);
            var call = Expression.Call(instance, method, messageParameter);

            return Expression.Lambda<Action<object?, T>>(call, targetParameter, messageParameter).Compile();
        }
    }
}
