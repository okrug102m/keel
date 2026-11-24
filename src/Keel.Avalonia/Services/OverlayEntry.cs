using Avalonia.Controls;
using Avalonia.Input;
using Keel.Models;
namespace Keel.Services;
/// <summary>
/// One overlay on the stack: what it shows, where it sits and how it is dismissed.
/// </summary>
internal sealed class OverlayEntry
{
    public OverlayEntry(Control content, OverlayOptions options, Action close, Border? backdrop)
    {
        Content = content;
        Options = options;
        Close = close;
        Backdrop = backdrop;
        Placement = options.Placement;
    }

    public Control Content { get; }

    /// <summary>Element that had the focus when the overlay opened; it gets the focus back on close.</summary>
    public IInputElement? PreviousFocus { get; set; }

    /// <summary>Tab navigation of the content before the overlay forced the cycle; <c>null</c> when it did not.</summary>
    public KeyboardNavigationMode? TabNavigation { get; set; }

    /// <summary>Whether the content had to be made focusable to receive the keys.</summary>
    public bool MadeFocusable { get; set; }

    public Action Close { get; }

    public Border? Backdrop { get; }

    public OverlayOptions Options { get; set; }

    public OverlayPlacement Placement { get; set; }

    public OverlayBox? DraggedBox { get; set; }

    public OverlayBox? Box { get; set; }
}
