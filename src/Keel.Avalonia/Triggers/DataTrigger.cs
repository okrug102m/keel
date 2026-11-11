using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;

namespace Keel.Triggers;

/// <summary>
/// Applies a style while a bound value equals the expected one:
/// <c>&lt;Border keel:DataTrigger.Value="{Binding State}" keel:DataTrigger.Equal="Failed"
/// keel:DataTrigger.Style="{StaticResource FailedBorder}" /&gt;</c>. The value is a normal binding, so nothing is
/// parsed as code and trimming is not affected.
/// </summary>
public static class DataTrigger
{
    /// <summary>Bound value to compare.</summary>
    public static readonly AttachedProperty<object?> ValueProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, object?>("Value");

    /// <summary>Expected value; comparison uses <see cref="object.Equals(object?, object?)"/> and the string form.</summary>
    public static readonly AttachedProperty<object?> EqualProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, object?>("Equal");

    /// <summary>Style applied while the values are equal.</summary>
    public static readonly AttachedProperty<Style?> StyleProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, Style?>("Style");

    static DataTrigger()
    {
        ValueProperty.Changed.AddClassHandler<Control>((control, _) => Evaluate(control));
        EqualProperty.Changed.AddClassHandler<Control>((control, _) => Evaluate(control));
        StyleProperty.Changed.AddClassHandler<Control>((control, _) => Evaluate(control));
    }

    /// <summary>Reads the bound value.</summary>
    public static object? GetValue(AvaloniaObject target) => target.GetValue(ValueProperty);

    /// <summary>Sets the bound value.</summary>
    public static void SetValue(AvaloniaObject target, object? value) => target.SetValue(ValueProperty, value);

    /// <summary>Reads the expected value.</summary>
    public static object? GetEqual(AvaloniaObject target) => target.GetValue(EqualProperty);

    /// <summary>Sets the expected value.</summary>
    public static void SetEqual(AvaloniaObject target, object? value) => target.SetValue(EqualProperty, value);

    /// <summary>Reads the style.</summary>
    public static Style? GetStyle(AvaloniaObject target) => target.GetValue(StyleProperty);

    /// <summary>Sets the style.</summary>
    public static void SetStyle(AvaloniaObject target, Style? value) => target.SetValue(StyleProperty, value);

    private static void Evaluate(Control control)
    {
        Behaviors.BehaviorSupport.Replace(control, typeof(DataTrigger), () =>
        {
            if (GetStyle(control) is not { } style)
            {
                return null;
            }

            TriggerSupport.Apply(control, style, TriggerSupport.AreEqual(GetValue(control), GetEqual(control)));
            return new Behaviors.ActionSubscription(() => TriggerSupport.Apply(control, style, active: false));
        });
    }
}
