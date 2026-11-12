using Avalonia;
using Avalonia.Controls;

namespace Keel.Behaviors;

/// <summary>
/// Hides a control while the condition holds, the inverse of <see cref="VisibleWhen"/>:
/// <c>keel:CollapsedWhen.Value="{Binding IsEmpty}"</c>.
/// </summary>
public static class CollapsedWhen
{
    /// <summary>Condition that hides the control.</summary>
    public static readonly AttachedProperty<bool> ValueProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, bool>("Value");

    static CollapsedWhen()
    {
        ValueProperty.Changed.AddClassHandler<Control>(OnValueChanged);
    }

    /// <summary>Reads the condition.</summary>
    public static bool GetValue(AvaloniaObject target) => target.GetValue(ValueProperty);

    /// <summary>Sets the condition.</summary>
    public static void SetValue(AvaloniaObject target, bool value) => target.SetValue(ValueProperty, value);

    private static void OnValueChanged(Control control, AvaloniaPropertyChangedEventArgs args)
    {
        control.IsVisible = !args.GetNewValue<bool>();
    }
}
