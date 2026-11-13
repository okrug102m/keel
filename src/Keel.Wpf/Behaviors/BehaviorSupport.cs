using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace Keel.Behaviors;

/// <summary>
/// Bookkeeping shared by the WPF behaviors: every behavior owns one subscription per element, keyed by the
/// behavior type. Re-applying a behavior replaces only its own subscription, leaving the tree releases
/// subscriptions, and coming back builds them again from the factory kept for that.
/// </summary>
internal static class BehaviorSupport
{
    private static readonly ConditionalWeakTable<FrameworkElement, SubscriptionSet> Subscriptions = new();

    /// <summary>
    /// Replaces the subscription of <paramref name="key"/> with the one <paramref name="attach"/> returns.
    /// </summary>
    public static void Replace(FrameworkElement element, object key, Func<IDisposable?> attach)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(attach);

        var set = Subscriptions.GetValue(element, _ => new SubscriptionSet());

        // Фабрика живёт дольше подписки: элемент выгружается и загружается снова (виртуализация, смена
        // вкладки, пересборка шаблона), и поведение собирается заново без повторного изменения свойства.
        set.Factories[key] = attach;

        Detach(set, key);

        var created = attach();

        if (created is not null)
        {
            set.Items[key] = created;
        }

        if (set.Hooked)
        {
            return;
        }

        set.Hooked = true;
        element.Unloaded += OnUnloaded;
        element.Loaded += OnLoaded;
    }

    /// <summary>
    /// Releases everything tracked for <paramref name="element"/>.
    /// </summary>
    public static void Release(FrameworkElement element)
    {
        if (!Subscriptions.TryGetValue(element, out var set))
        {
            return;
        }

        Unhook(element, set);

        foreach (var subscription in set.Items.Values)
        {
            subscription.Dispose();
        }

        set.Items.Clear();
        set.Factories.Clear();
        Subscriptions.Remove(element);
    }

    /// <summary>
    /// Releases only the subscription of <paramref name="key"/>.
    /// </summary>
    public static void Release(FrameworkElement element, object key)
    {
        if (!Subscriptions.TryGetValue(element, out var set))
        {
            return;
        }

        Detach(set, key);
        set.Factories.Remove(key);

        if (set.Items.Count == 0 && set.Factories.Count == 0)
        {
            Unhook(element, set);
            Subscriptions.Remove(element);
        }
    }

    /// <summary>
    /// Executes <paramref name="command"/> when it can run with <paramref name="parameter"/>.
    /// </summary>
    public static bool TryExecute(ICommand? command, object? parameter)
    {
        if (command?.CanExecute(parameter) != true)
        {
            return false;
        }

        command.Execute(parameter);

        return true;
    }

    private static void Detach(SubscriptionSet set, object key)
    {
        if (set.Items.Remove(key, out var subscription))
        {
            subscription.Dispose();
        }
    }

    private static void Unhook(FrameworkElement element, SubscriptionSet set)
    {
        if (!set.Hooked)
        {
            return;
        }

        set.Hooked = false;
        element.Unloaded -= OnUnloaded;
        element.Loaded -= OnLoaded;
    }

    private static void OnUnloaded(object sender, RoutedEventArgs args)
    {
        _ = args;

        if (sender is not FrameworkElement element || !Subscriptions.TryGetValue(element, out var set))
        {
            return;
        }

        // Выгрузились из дерева: снимаем подписки, но фабрики остаются, чтобы собрать их при загрузке.
        foreach (var subscription in set.Items.Values)
        {
            subscription.Dispose();
        }

        set.Items.Clear();
    }

    private static void OnLoaded(object sender, RoutedEventArgs args)
    {
        _ = args;

        if (sender is FrameworkElement element && Subscriptions.TryGetValue(element, out var set))
        {
            Reattach(set);
        }
    }

    private static void Reattach(SubscriptionSet set)
    {
        // Фабрика может сама вызвать Replace: не зацикливаемся.
        if (set.Reattaching)
        {
            return;
        }

        set.Reattaching = true;

        try
        {
            foreach (var (key, attach) in set.Factories.ToArray())
            {
                if (set.Items.ContainsKey(key))
                {
                    continue;
                }

                var created = attach();

                if (created is not null)
                {
                    set.Items[key] = created;
                }
            }
        }
        finally
        {
            set.Reattaching = false;
        }
    }

    private sealed class SubscriptionSet
    {
        public Dictionary<object, IDisposable> Items { get; } = new();

        public Dictionary<object, Func<IDisposable?>> Factories { get; } = new();

        public bool Hooked { get; set; }

        public bool Reattaching { get; set; }
    }
}

/// <summary>
/// Handle that removes the subscription it was created for.
/// </summary>
internal sealed class ActionSubscription : IDisposable
{
    private Action? _dispose;

    public ActionSubscription(Action dispose) => _dispose = dispose;

    public void Dispose()
    {
        var dispose = Interlocked.Exchange(ref _dispose, null);
        dispose?.Invoke();
    }
}
