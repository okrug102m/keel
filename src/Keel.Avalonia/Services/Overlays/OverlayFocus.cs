using Avalonia.Input;
using Avalonia.VisualTree;


namespace Keel.Services.Overlays;

/// <summary>
/// Focus of an overlay: the cycle stays inside it while it is open, the first field is ready for typing, and
/// the element that had the focus gets it back when the layer closes.
/// </summary>
internal static class OverlayFocus
{
    public static void Enter(OverlayEntry entry, IFocusManager? manager)
    {
        entry.PreviousFocus = manager?.GetFocusedElement();
        entry.TabNavigation = KeyboardNavigation.GetTabNavigation(entry.Content);
        KeyboardNavigation.SetTabNavigation(entry.Content, KeyboardNavigationMode.Cycle);

        if (FirstFocusable(entry.Content) is { } target)
        {
            _ = target.Focus();
            return;
        }

        // Nothing focusable inside yet: the content itself takes the keys, so Escape and the shortcuts work.
        if (!entry.Content.Focusable)
        {
            entry.Content.Focusable = true;
            entry.MadeFocusable = true;
        }

        _ = entry.Content.Focus();
    }

    public static void Restore(OverlayEntry entry, bool focusWasInside)
    {
        if (entry.TabNavigation is { } tabNavigation)
        {
            KeyboardNavigation.SetTabNavigation(entry.Content, tabNavigation);
            entry.TabNavigation = null;
        }

        if (entry.MadeFocusable)
        {
            entry.Content.Focusable = false;
            entry.MadeFocusable = false;
        }

        if (!focusWasInside
          || entry.PreviousFocus is not InputElement { Focusable: true } previous
          || previous is not Avalonia.Visual visual
          || !visual.IsAttachedToVisualTree())
        {
            return;
        }

        _ = previous.Focus();
    }

    public static bool IsInside(Avalonia.Visual root, Avalonia.Visual? node)
    {
        for (var current = node; current is not null; current = current.GetVisualParent())
        {
            if (ReferenceEquals(current, root))
            {
                return true;
            }
        }

        return false;
    }

    private static InputElement? FirstFocusable(Avalonia.Visual root)
    {
        return root.GetVisualDescendants()
          .OfType<InputElement>()
          .FirstOrDefault(element => element.Focusable && element.IsEffectivelyEnabled && element.IsEffectivelyVisible);
    }
}
