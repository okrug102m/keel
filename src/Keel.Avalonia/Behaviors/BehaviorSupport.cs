using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;

namespace Keel.Behaviors;

/// <summary>
/// Bookkeeping shared by the Avalonia behaviors: every behavior owns one subscription per control, keyed by
/// the behavior itself. Re-applying a behavior replaces only its own subscription, and leaving the visual
/// tree releases every subscription of the control.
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

        if (set.Items.Remove(key, out var previous))
        {
            previous.Dispose();
        }

        var created = attach();

        if (created is null)
        {
            return;
        }

        set.Items[key] = created;

        if (!set.Hooked)
        {
            set.Hooked = true;
            control.DetachedFromVisualTree += OnDetached;
        }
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

        if (set.Hooked)
        {
            control.DetachedFromVisualTree -= OnDetached;
            set.Hooked = false;
        }

        foreach (var subscription in set.Items.Values)
        {
            subscription.Dispose();
        }

        set.Items.Clear();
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

        if (set.Items.Remove(key, out var subscription))
        {
            subscription.Dispose();
        }

        if (set.Items.Count == 0)
        {
            if (set.Hooked)
            {
                control.DetachedFromVisualTree -= OnDetached;
            }

            Subscriptions.Remove(control);
        }
    }

    private static void OnDetached(object? sender, VisualTreeAttachmentEventArgs args)
    {
        _ = args;

        if (sender is Control control)
        {
            Release(control);
        }
    }

    private sealed class SubscriptionSet
    {
        public Dictionary<object, IDisposable> Items { get; } = new();

        public bool Hooked { get; set; }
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
