using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;

namespace Keel.Behaviors;

/// <summary>
/// Bookkeeping shared by the Avalonia behaviors: every behavior owns one subscription per control, keyed by
/// the behavior itself. Re-applying a behavior replaces only its own subscription, leaving the visual tree
/// releases subscriptions, and coming back builds them again from the factory kept for that.
/// </summary>
internal static class BehaviorSupport
{
    private static readonly ConditionalWeakTable<Control, SubscriptionSet> Subscriptions = new();

    /// <summary>
    /// Replaces the subscription of <paramref name="key"/> with the one <paramref name="attach"/> returns.
    /// </summary>
    public static void Replace(Control control, object key, Func<IDisposable?> attach)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(attach);

        var set = Subscriptions.GetValue(control, _ => new SubscriptionSet());

        // Фабрика живёт дольше подписки: элемент уходит из дерева и возвращается (виртуализация,
        // смена вкладки, пересборка шаблона), и поведение собирается заново без нового изменения свойства.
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
        control.DetachedFromVisualTree += OnDetached;
        control.AttachedToVisualTree += OnAttached;
    }

    /// <summary>
    /// Releases everything tracked for <paramref name="control"/>.
    /// </summary>
    public static void Release(Control control)
    {
        if (!Subscriptions.TryGetValue(control, out var set))
        {
            return;
        }

        Unhook(control, set);

        foreach (var subscription in set.Items.Values)
        {
            subscription.Dispose();
        }

        set.Items.Clear();
        set.Factories.Clear();
        Subscriptions.Remove(control);
    }

    /// <summary>
    /// Releases only the subscription of <paramref name="key"/>.
    /// </summary>
    public static void Release(Control control, object key)
    {
        if (!Subscriptions.TryGetValue(control, out var set))
        {
            return;
        }

        Detach(set, key);
        set.Factories.Remove(key);

        if (set.Items.Count == 0 && set.Factories.Count == 0)
        {
            Unhook(control, set);
            Subscriptions.Remove(control);
        }
    }

    private static void Detach(SubscriptionSet set, object key)
    {
        if (set.Items.Remove(key, out var subscription))
        {
            subscription.Dispose();
        }
    }

    private static void Unhook(Control control, SubscriptionSet set)
    {
        if (!set.Hooked)
        {
            return;
        }

        set.Hooked = false;
        control.DetachedFromVisualTree -= OnDetached;
        control.AttachedToVisualTree -= OnAttached;
    }

    private static void OnDetached(object? sender, VisualTreeAttachmentEventArgs args)
    {
        _ = args;

        if (sender is not Control control || !Subscriptions.TryGetValue(control, out var set))
        {
            return;
        }

        // Ушли из дерева: снимаем подписки, но фабрики остаются, чтобы собрать их на возвращении.
        foreach (var subscription in set.Items.Values)
        {
            subscription.Dispose();
        }

        set.Items.Clear();
    }

    private static void OnAttached(object? sender, VisualTreeAttachmentEventArgs args)
    {
        _ = args;

        if (sender is Control control && Subscriptions.TryGetValue(control, out var set))
        {
            Reattach(set);
        }
    }

    private static void Reattach(SubscriptionSet set)
    {
        // Фабрика может сама вызвать Replace (например, жест ждёт окно): не зацикливаемся.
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
