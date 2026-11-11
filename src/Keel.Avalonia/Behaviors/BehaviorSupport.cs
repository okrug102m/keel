using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;

namespace Keel.Behaviors;

/// <summary>
/// Bookkeeping shared by the behaviors: one subscription per control, released when the control leaves the
/// visual tree so a recycled template does not keep a live handler.
/// </summary>
internal static class BehaviorSupport
{
    private static readonly ConditionalWeakTable<Control, List<IDisposable>> Subscriptions = new();

    /// <summary>
    /// Adds <paramref name="subscription"/> to the control's list; when the control is detached, every
    /// subscription of that control is disposed and forgotten.
    /// </summary>
    public static void Track(Control control, IDisposable subscription)
    {
        Subscriptions.GetOrCreateValue(control).Add(subscription);
        control.DetachedFromVisualTree += OnDetached;
    }

    /// <summary>
    /// Releases everything tracked for <paramref name="control"/>.
    /// </summary>
    public static void Release(Control control)
    {
        if (!Subscriptions.TryGetValue(control, out var list))
        {
            return;
        }

        foreach (var subscription in list)
        {
            subscription.Dispose();
        }

        list.Clear();
    }

    private static void OnDetached(object? sender, VisualTreeAttachmentEventArgs args)
    {
        if (sender is Control control)
        {
            control.DetachedFromVisualTree -= OnDetached;
            Release(control);
        }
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
