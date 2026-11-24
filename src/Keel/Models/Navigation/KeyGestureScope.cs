namespace Keel.Models.Navigation;

/// <summary>
/// Reach of a keyboard shortcut: the control it is attached to, or the window that contains it.
/// </summary>
public enum KeyGestureScope
{
    /// <summary>The shortcut works while the focus is inside the control.</summary>
    Element,

    /// <summary>The shortcut works anywhere in the window of the control.</summary>
    Window,
}
