using Avalonia;
using Avalonia.Controls;

namespace Keel.Behaviors;

/// <summary>
/// Focuses the control once it appears on the screen: <c>keel:Focus.OnAttach="True"</c>. The subscription is
/// released with the control, so a template that is recreated focuses its own instance.
/// </summary>
public static class Focus
{
    /// <summary>Focus the control as soon as it is attached to the visual tree.</summary>
    public static readonly AttachedProperty<bool> OnAttachProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, bool>("OnAttach");

    static Focus()
    {
        OnAttachProperty.Changed.AddClassHandler<Control>(OnOnAttachChanged);
    }

    /// <summary>Reads the flag.</summary>
    public static bool GetOnAttach(AvaloniaObject target) => target.GetValue(OnAttachProperty);

    /// <summary>Sets the flag.</summary>
    public static void SetOnAttach(AvaloniaObject target, bool value) => target.SetValue(OnAttachProperty, value);

    private static void OnOnAttachChanged(Control control, AvaloniaPropertyChangedEventArgs args)
    {
        BehaviorSupport.Replace(control, typeof(Focus), () =>
        {
            if (!args.GetNewValue<bool>())
            {
                return null;
            }

            if (TopLevel.GetTopLevel(control) is not null)
            {
                control.Focus();
                return null;
            }

            void focusOnAttach(object? sender, VisualTreeAttachmentEventArgs attachment)
            {
                _ = sender;
                _ = attachment;

                control.AttachedToVisualTree -= focusOnAttach;
                control.Focus();
            }

            control.AttachedToVisualTree += focusOnAttach;
            return new ActionSubscription(() => control.AttachedToVisualTree -= focusOnAttach);
        });
    }
}
