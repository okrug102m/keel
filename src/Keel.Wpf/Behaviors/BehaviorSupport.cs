using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;

namespace Keel.Behaviors;

/// <summary>
/// Bookkeeping shared by the WPF behaviors: every behavior owns one subscription per element, keyed by the
/// behavior type. Re-applying a behavior replaces only its own subscription, and leaving the tree releases
/// every subscription of the element.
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
            element.Unloaded += OnUnloaded;
        }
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

        if (set.Hooked)
        {
            element.Unloaded -= OnUnloaded;
            set.Hooked = false;
        }

        foreach (var subscription in set.Items.Values)
        {
            subscription.Dispose();
        }

        set.Items.Clear();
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

        if (set.Items.Remove(key, out var subscription))
        {
            subscription.Dispose();
        }

        if (set.Items.Count == 0)
        {
            if (set.Hooked)
            {
                element.Unloaded -= OnUnloaded;
            }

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

    private static void OnUnloaded(object sender, RoutedEventArgs args)
    {
        _ = args;

        if (sender is FrameworkElement element)
        {
            Release(element);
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
