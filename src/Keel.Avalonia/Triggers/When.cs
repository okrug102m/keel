using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;

namespace Keel.Triggers;

/// <summary>
/// Applies a style while a condition is true:
/// <c>&lt;Border keel:When.Condition="{Binding IsActive}" keel:When.Style="{StaticResource ActiveBorder}" /&gt;</c>.
/// The condition is an ordinary binding, so compiled bindings and trimming keep working; nothing is evaluated
/// as code.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
  "Naming",
  "CA1716:Identifiers should not match keywords",
  Justification = "The name is the point: When reads as a condition in XAML.")]
public static class When
{
    /// <summary>Condition; a binding to a bool or to anything with truthiness.</summary>
    public static readonly AttachedProperty<object?> ConditionProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, object?>("Condition");

    /// <summary>Style applied while the condition is true.</summary>
    public static readonly AttachedProperty<Style?> StyleProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, Style?>("Style");

    static When()
    {
        ConditionProperty.Changed.AddClassHandler<Control>((control, _) => Evaluate(control));
        StyleProperty.Changed.AddClassHandler<Control>((control, _) => Evaluate(control));
    }

    /// <summary>Reads the condition.</summary>
    public static object? GetCondition(AvaloniaObject target) => target.GetValue(ConditionProperty);

    /// <summary>Sets the condition.</summary>
    public static void SetCondition(AvaloniaObject target, object? value) => target.SetValue(ConditionProperty, value);

    /// <summary>Reads the style.</summary>
    public static Style? GetStyle(AvaloniaObject target) => target.GetValue(StyleProperty);

    /// <summary>Sets the style.</summary>
    public static void SetStyle(AvaloniaObject target, Style? value) => target.SetValue(StyleProperty, value);

    internal static void Evaluate(Control control)
    {
        Behaviors.BehaviorSupport.Replace(control, typeof(When), () =>
        {
            if (GetStyle(control) is not { } style)
            {
                return null;
            }

            TriggerSupport.Apply(control, style, TriggerSupport.IsOn(GetCondition(control)));
            return new Behaviors.ActionSubscription(() => TriggerSupport.Apply(control, style, active: false));
        });
    }
}
