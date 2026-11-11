using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;

namespace Keel.Triggers;

/// <summary>
/// Applies a style when several bound conditions hold at once:
/// <c>keel:MultiDataTrigger.First="{Binding IsDirty}" keel:MultiDataTrigger.Second="{Binding IsValid}"</c>.
/// Three conditions cover the practical cases without turning into a rule engine.
/// </summary>
public static class MultiDataTrigger
{
    /// <summary>First condition.</summary>
    public static readonly AttachedProperty<object?> FirstProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, object?>("First");

    /// <summary>Second condition.</summary>
    public static readonly AttachedProperty<object?> SecondProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, object?>("Second");

    /// <summary>Third, optional condition.</summary>
    public static readonly AttachedProperty<object?> ThirdProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, object?>("Third");

    /// <summary>Style applied while every condition is on.</summary>
    public static readonly AttachedProperty<Style?> StyleProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, Style?>("Style");

    static MultiDataTrigger()
    {
        FirstProperty.Changed.AddClassHandler<Control>((control, _) => Evaluate(control));
        SecondProperty.Changed.AddClassHandler<Control>((control, _) => Evaluate(control));
        ThirdProperty.Changed.AddClassHandler<Control>((control, _) => Evaluate(control));
        StyleProperty.Changed.AddClassHandler<Control>((control, _) => Evaluate(control));
    }

    /// <summary>Reads the first condition.</summary>
    public static object? GetFirst(AvaloniaObject target) => target.GetValue(FirstProperty);

    /// <summary>Sets the first condition.</summary>
    public static void SetFirst(AvaloniaObject target, object? value) => target.SetValue(FirstProperty, value);

    /// <summary>Reads the second condition.</summary>
    public static object? GetSecond(AvaloniaObject target) => target.GetValue(SecondProperty);

    /// <summary>Sets the second condition.</summary>
    public static void SetSecond(AvaloniaObject target, object? value) => target.SetValue(SecondProperty, value);

    /// <summary>Reads the third condition.</summary>
    public static object? GetThird(AvaloniaObject target) => target.GetValue(ThirdProperty);

    /// <summary>Sets the third condition.</summary>
    public static void SetThird(AvaloniaObject target, object? value) => target.SetValue(ThirdProperty, value);

    /// <summary>Reads the style.</summary>
    public static Style? GetStyle(AvaloniaObject target) => target.GetValue(StyleProperty);

    /// <summary>Sets the style.</summary>
    public static void SetStyle(AvaloniaObject target, Style? value) => target.SetValue(StyleProperty, value);

    private static void Evaluate(Control control)
    {
        Behaviors.BehaviorSupport.Replace(control, typeof(MultiDataTrigger), () =>
        {
            if (GetStyle(control) is not { } style)
            {
                return null;
            }

            var active = TriggerSupport.IsOn(GetFirst(control))
              && TriggerSupport.IsOn(GetSecond(control))
              && (GetThird(control) is null || TriggerSupport.IsOn(GetThird(control)));

            TriggerSupport.Apply(control, style, active);
            return new Behaviors.ActionSubscription(() => TriggerSupport.Apply(control, style, active: false));
        });
    }
}
