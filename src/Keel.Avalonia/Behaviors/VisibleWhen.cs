using Avalonia;
using Avalonia.Controls;

namespace Keel.Behaviors;

/// <summary>
/// Shows a control only while the condition holds: <c>keel:VisibleWhen.Value="{Binding IsReady}"</c>.
/// </summary>
public static class VisibleWhen
{
    /// <summary>Condition that makes the control visible.</summary>
    public static readonly AttachedProperty<bool> ValueProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, bool>("Value", defaultValue: true);

    static VisibleWhen()
    {
        ValueProperty.Changed.AddClassHandler<Control>(OnValueChanged);
    }

    /// <summary>Reads the condition.</summary>
    public static bool GetValue(AvaloniaObject target) => target.GetValue(ValueProperty);

    /// <summary>Sets the condition.</summary>
    public static void SetValue(AvaloniaObject target, bool value) => target.SetValue(ValueProperty, value);

    private static void OnValueChanged(Control control, AvaloniaPropertyChangedEventArgs args)
    {
        control.IsVisible = args.GetNewValue<bool>();
    }
}
