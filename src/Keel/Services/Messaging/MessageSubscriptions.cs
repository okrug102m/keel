using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Keel.Services.Messaging;

internal abstract class Subscription<T>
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

    public virtual bool IsAlive => true;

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

internal sealed class ActionSubscription<T> : Subscription<T>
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

internal sealed class AsyncSubscription<T> : Subscription<T>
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

internal sealed class WeakActionSubscription<T> : Subscription<T>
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

    public override bool IsAlive => _target is null || _target.IsAlive;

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
    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2075",
      Justification = "The fields of the compiler-generated closure are read only to distinguish a capturing lambda; the method that created it roots them.")]
    private static bool IsCapturingClosure(object target)
    {
        var type = target.GetType();

        return type.IsDefined(typeof(CompilerGeneratedAttribute), false)
          && type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Length > 0;
    }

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
