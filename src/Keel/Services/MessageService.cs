using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// Publish/subscribe channel that holds subscribers weakly: a view model that forgot to
/// unsubscribe can still be collected, and dead subscriptions are pruned on the next publish.
/// </summary>
public sealed class MessageService : IMessengerService
{
    private readonly object _gate = new();
    private readonly Dictionary<Type, List<Subscription>> _subscribers = new();

    public void Subscribe<T>(Action<T> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        var subscription = Subscription<T>.Create(handler);

        lock (_gate)
        {
            if (!_subscribers.TryGetValue(typeof(T), out var list))
            {
                list = new List<Subscription>();
                _subscribers.Add(typeof(T), list);
            }

            list.Add(subscription);
        }
    }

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
            if (list.Count == 0)
            {
                _subscribers.Remove(typeof(T));
            }
        }
    }

    public void Publish<T>(T message)
    {
        Subscription[] snapshot;
        lock (_gate)
        {
            if (!_subscribers.TryGetValue(typeof(T), out var list) || list.Count == 0)
            {
                return;
            }

            snapshot = list.ToArray();
        }

        List<Exception>? errors = null;
        List<Subscription>? collected = null;

        foreach (var subscription in snapshot)
        {
            bool delivered;
            try
            {
                delivered = subscription.TryInvoke(message);
            }
            catch (Exception exception)
            {
                delivered = true;
                (errors ??= new List<Exception>()).Add(exception);
            }

            if (!delivered)
            {
                (collected ??= new List<Subscription>()).Add(subscription);
            }
        }

        if (collected != null)
        {
            Remove(collected);
        }

        if (errors != null)
        {
            throw new AggregateException("One or more message handlers failed.", errors);
        }
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);

        lock (_gate)
        {
            _subscribers.Clear();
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

            foreach (var type in _subscribers.Where(pair => pair.Value.Count == 0).Select(pair => pair.Key).ToArray())
            {
                _subscribers.Remove(type);
            }
        }
    }

    private abstract class Subscription
    {
        public abstract bool TryInvoke(object? message);

        public abstract bool Matches(Delegate handler);
    }

    private sealed class Subscription<T> : Subscription
    {
        private readonly WeakReference? _target;
        private readonly MethodInfo _method;
        private readonly Action<object?, object?> _invoker;

        private Subscription(WeakReference? target, MethodInfo method, Action<object?, object?> invoker)
        {
            _target = target;
            _method = method;
            _invoker = invoker;
        }

        public static Subscription<T> Create(Action<T> handler)
        {
            var method = handler.Method;
            var target = handler.Target;

            if (target == null)
            {
                return new Subscription<T>(null, method, Compile(method, isStatic: true));
            }

            if (IsCapturingClosure(target))
            {
                throw new ArgumentException(
                  "The handler captures state in a closure, so the subscription would be collected immediately " +
                  "and silently stop receiving messages. Subscribe with a method group instead, " +
                  "for example: messenger.Subscribe<T>(this.OnMessage).",
                  nameof(handler));
            }

            return new Subscription<T>(new WeakReference(target), method, Compile(method, isStatic: false));
        }

        public override bool TryInvoke(object? message)
        {
            var instance = _target?.Target;
            if (_target != null && instance == null)
            {
                return false;
            }

            _invoker(instance, message);
            return true;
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

        private static bool IsCapturingClosure(object target)
        {
            var type = target.GetType();
            return type.IsDefined(typeof(CompilerGeneratedAttribute), false)
              && type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Length > 0;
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
