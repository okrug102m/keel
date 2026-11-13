using Avalonia;
using Avalonia.Controls;

namespace Keel.Behaviors;

/// <summary>
/// Focuses the control every time the bound counter changes:
/// <c>keel:FocusTrigger.Value="{Binding FocusRequest}"</c>. A view model bumps the counter instead of setting a
/// flag back to <c>false</c>, so the focus returns on each new event (a new message, a failed send).
/// </summary>
/// <remarks>
/// Zero and negative values are ignored, which keeps the initial binding from stealing the focus. When the
/// control is not in the visual tree yet, the focus is moved once it attaches.
/// </remarks>
public static class FocusTrigger
{
    /// <summary>Counter that moves the focus on every change.</summary>
    public static readonly AttachedProperty<int> ValueProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, int>("Value");

    static FocusTrigger()
    {
        ValueProperty.Changed.AddClassHandler<Control>(OnValueChanged);
    }

    /// <summary>Reads the counter.</summary>
    public static int GetValue(AvaloniaObject target) => target.GetValue(ValueProperty);

    /// <summary>Sets the counter.</summary>
    public static void SetValue(AvaloniaObject target, int value) => target.SetValue(ValueProperty, value);

    private static void OnValueChanged(Control control, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.GetNewValue<int>() <= 0)
        {
            return;
        }

        if (TopLevel.GetTopLevel(control) is null)
        {
            void focusOnAttach(object? sender, VisualTreeAttachmentEventArgs attachment)
            {
                _ = sender;
                _ = attachment;

                control.AttachedToVisualTree -= focusOnAttach;
                _ = control.Focus();
            }

            control.AttachedToVisualTree += focusOnAttach;
            return;
        }

        _ = control.Focus();
    }
}
