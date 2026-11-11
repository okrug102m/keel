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
    private readonly object gate = new object();
    private readonly Dictionary<Type, List<Subscription>> subscribers =
      new Dictionary<Type, List<Subscription>>();

    public void Subscribe<T>(Action<T> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        var subscription = Subscription<T>.Create(handler);

        lock (gate)
        {
            if (!subscribers.TryGetValue(typeof(T), out var list))
            {
                list = new List<Subscription>();
                subscribers.Add(typeof(T), list);
            }

            list.Add(subscription);
        }
    }

    public void Unsubscribe<T>(Action<T> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        lock (gate)
        {
            if (!subscribers.TryGetValue(typeof(T), out var list))
            {
                return;
            }

            list.RemoveAll(subscription => subscription.Matches(handler));
            if (list.Count == 0)
            {
                subscribers.Remove(typeof(T));
            }
        }
    }

    public void Publish<T>(T message)
    {
        Subscription[] snapshot;
        lock (gate)
        {
            if (!subscribers.TryGetValue(typeof(T), out var list) || list.Count == 0)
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

        lock (gate)
        {
            subscribers.Clear();
        }
    }

    private void Remove(List<Subscription> collected)
    {
        lock (gate)
        {
            foreach (var list in subscribers.Values)
            {
                list.RemoveAll(collected.Contains);
            }

            foreach (var type in subscribers.Where(pair => pair.Value.Count == 0).Select(pair => pair.Key).ToArray())
            {
                subscribers.Remove(type);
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
        private readonly WeakReference? target;
        private readonly MethodInfo method;
        private readonly Action<object?, object?> invoker;

        private Subscription(WeakReference? target, MethodInfo method, Action<object?, object?> invoker)
        {
            this.target = target;
            this.method = method;
            this.invoker = invoker;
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
            var instance = target?.Target;
            if (target != null && instance == null)
            {
                return false;
            }

            invoker(instance, message);
            return true;
        }

        public override bool Matches(Delegate handler)
        {
            if (handler.Method != method)
            {
                return false;
            }

            return target == null
              ? handler.Target == null
              : ReferenceEquals(target.Target, handler.Target);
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
