using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// Publish/subscribe channel. Synchronous subscribers are held weakly by default, so a view model that
/// forgot to unsubscribe can still be collected and dead subscriptions are pruned on the next publish;
/// asynchronous and strong subscriptions are held explicitly and must be disposed.
/// </summary>
public sealed class MessageService : IMessengerService
{
    private readonly object _gate = new();
    private readonly IUiDispatcher _dispatcher;
    private readonly Dictionary<Type, List<Subscription>> _subscribers = new();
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
    public IDisposable Subscribe<T>(Action<T> handler) => Subscribe(handler, new MessageSubscription());

    /// <inheritdoc />
    public IDisposable Subscribe<T>(Action<T> handler, MessageSubscription options)
    {
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentNullException.ThrowIfNull(options);

        return Add(typeof(T), Subscription.ForAction(handler, options));
    }

    /// <inheritdoc />
    public IDisposable Subscribe<T>(Func<T, CancellationToken, Task> handler, MessageSubscription? options = null)
    {
        ArgumentNullException.ThrowIfNull(handler);

        options ??= new MessageSubscription { Weak = false };

        if (options.Weak)
        {
            throw new ArgumentException(
              "An asynchronous handler cannot be held weakly: the state it awaits would be collected. " +
              "Pass MessageSubscription { Weak = false } and dispose the subscription.",
              nameof(options));
        }

        return Add(typeof(T), new DelegateSubscription<T>(handler, options));
    }

    /// <inheritdoc />
    public void Unsubscribe<T>(Action<T> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        lock (_gate)
        {
            if (!_subscribers.TryGetValue(typeof(T), out var list))
            {
                return;
            }

            list.RemoveAll(subscription => subscription.Matches(handler));
            Prune();
        }
    }

    /// <inheritdoc />
    public void Publish<T>(T message) => PublishAsync(message, CancellationToken.None).ConfigureAwait(false).GetAwaiter().GetResult();

    /// <inheritdoc />
    public async Task PublishAsync<T>(T message, CancellationToken cancellationToken = default)
    {
        var snapshot = Snapshot(typeof(T));
        List<Exception>? errors = null;
        List<Subscription>? dead = null;

        foreach (var subscription in snapshot)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (subscription.Filter != null && !subscription.Filter(message!))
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

        if (dead != null)
        {
            Remove(dead);
        }

        if (errors != null)
        {
            throw new AggregateException("One or more message handlers failed.", errors);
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

        if (responder == null)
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
            _subscribers.Clear();
            _responders.Clear();
        }
    }

    private Unsubscriber Add(Type type, Subscription subscription)
    {
        lock (_gate)
        {
            if (!_subscribers.TryGetValue(type, out var list))
            {
                list = [];
                _subscribers.Add(type, list);
            }

            list.Add(subscription);
        }

        return new Unsubscriber(() =>
        {
            lock (_gate)
            {
                if (_subscribers.TryGetValue(type, out var list))
                {
                    list.Remove(subscription);
                    Prune();
                }
            }
        });
    }

    private Subscription[] Snapshot(Type type)
    {
        lock (_gate)
        {
            return _subscribers.TryGetValue(type, out var list) ? list.ToArray() : [];
        }
    }

    private void Remove(List<Subscription> collected)
    {
        lock (_gate)
        {
            foreach (var list in _subscribers.Values)
            {
                list.RemoveAll(collected.Contains);
            }

            Prune();
        }
    }

    private void Prune()
    {
        foreach (var type in _subscribers.Where(pair => pair.Value.Count == 0).Select(pair => pair.Key).ToArray())
        {
            _subscribers.Remove(type);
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

    private abstract class Subscription
    {
        protected Subscription(MessageSubscription options)
        {
            Filter = options.Filter;
            DispatchToUi = options.DispatchToUi;
            Errors = options.Errors;
        }

        public Func<object, bool>? Filter { get; }

        public bool DispatchToUi { get; }

        public MessageErrorPolicy Errors { get; }

        public static Subscription ForAction<T>(Action<T> handler, MessageSubscription options)
        {
            return options.Weak
              ? WeakSubscription<T>.Create(handler, options)
              : new DelegateSubscription<T>(handler, options);
        }

        public abstract bool Matches(Delegate handler);

        /// <summary>
        /// Delivers the message and reports whether the target is still alive.
        /// </summary>
        public abstract Task<bool> InvokeAsync(object? message, IUiDispatcher dispatcher, CancellationToken cancellationToken);
    }

    private sealed class DelegateSubscription<T> : Subscription
    {
        private readonly Delegate _handler;

        public DelegateSubscription(Delegate handler, MessageSubscription options)
          : base(options)
        {
            _handler = handler;
        }

        public override bool Matches(Delegate handler) => handler.Equals(_handler);

        public override async Task<bool> InvokeAsync(object? message, IUiDispatcher dispatcher, CancellationToken cancellationToken)
        {
            if (DispatchToUi && !dispatcher.IsOnUiThread)
            {
                await dispatcher.InvokeAsync(() => Dispatch(message, cancellationToken)).ConfigureAwait(false);
                return true;
            }

            await Dispatch(message, cancellationToken).ConfigureAwait(false);
            return true;
        }

        private Task Dispatch(object? message, CancellationToken cancellationToken)
        {
            return _handler switch
            {
                Action<T> action => Run(action, (T)message!, cancellationToken),
                Func<T, CancellationToken, Task> asyncHandler => asyncHandler((T)message!, cancellationToken),
                _ => throw new InvalidOperationException($"Unsupported handler type {_handler.GetType()}."),
            };
        }

        private static Task Run(Action<T> action, T message, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            action(message);
            return Task.CompletedTask;
        }
    }

    private sealed class WeakSubscription<T> : Subscription
    {
        // Expression.Compile is the fast path but it needs dynamic code; under NativeAOT the delegate is
        // created from the method info instead, which is slower but supported.
        private static readonly bool CanCompile = RuntimeFeature.IsDynamicCodeSupported;

        private readonly WeakReference? _target;
        private readonly MethodInfo _method;
        private readonly Action<object?, object?>? _invoker;

        private WeakSubscription(WeakReference? target, MethodInfo method, Action<object?, object?>? invoker, MessageSubscription options)
          : base(options)
        {
            _target = target;
            _method = method;
            _invoker = invoker;
        }

        public static WeakSubscription<T> Create(Action<T> handler, MessageSubscription options)
        {
            var method = handler.Method;
            var target = handler.Target;

            if (target == null)
            {
                return new WeakSubscription<T>(null, method, CreateInvoker(method, isStatic: true), options);
            }

            if (IsCapturingClosure(target))
            {
                throw new ArgumentException(
                  "The handler captures state in a closure, so the subscription would be collected immediately " +
                  "and silently stop receiving messages. Subscribe with a method group instead, " +
                  "for example: messenger.Subscribe<T>(this.OnMessage).",
                  nameof(handler));
            }

            return new WeakSubscription<T>(new WeakReference(target), method, CreateInvoker(method, isStatic: false), options);
        }

        public override bool Matches(Delegate handler)
        {
            if (handler.Method != _method)
            {
                return false;
            }

            return _target == null
              ? handler.Target == null
              : ReferenceEquals(_target.Target, handler.Target);
        }

        public override Task<bool> InvokeAsync(object? message, IUiDispatcher dispatcher, CancellationToken cancellationToken)
        {
            var instance = _target?.Target;

            if (_target != null && instance == null)
            {
                return Task.FromResult(false);
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (DispatchToUi && !dispatcher.IsOnUiThread)
            {
                return dispatcher
                  .InvokeAsync(() => Invoke(instance, message))
                  .ContinueWith(_ => true, TaskScheduler.Default);
            }

            Invoke(instance, message);
            return Task.FromResult(true);
        }

        [UnconditionalSuppressMessage(
          "Trimming",
          "IL2075",
          Justification = "The type is the compiler-generated closure of the handler; it is rooted together with the method that created it.")]
        private static bool IsCapturingClosure(object target)
        {
            var type = target.GetType();
            return type.IsDefined(typeof(CompilerGeneratedAttribute), false)
              && type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Length > 0;
        }

        private void Invoke(object? instance, object? message)
        {
            if (_invoker != null)
            {
                _invoker(instance, message);
                return;
            }

            var handler = _method.CreateDelegate<Action<T>>(_target == null ? null : instance);
            handler((T)message!);
        }

        private static Action<object?, object?>? CreateInvoker(MethodInfo method, bool isStatic)
        {
            return CanCompile ? Compile(method, isStatic) : null;
        }

        private static Action<object?, object?> Compile(MethodInfo method, bool isStatic)
        {
            var targetParameter = Expression.Parameter(typeof(object), "target");
            var messageParameter = Expression.Parameter(typeof(object), "message");
            var instance = isStatic ? null : Expression.Convert(targetParameter, method.DeclaringType!);
            var call = Expression.Call(instance, method, Expression.Convert(messageParameter, typeof(T)));

            return Expression.Lambda<Action<object?, object?>>(call, targetParameter, messageParameter).Compile();
        }
    }
}
