using System.Windows;

namespace Keel.Triggers;

/// <summary>
/// Applies a style while a condition is true:
/// <c>&lt;Border keel:When.Condition="{Binding IsActive}" keel:When.Style="{StaticResource ActiveBorder}" /&gt;</c>.
/// The condition is an ordinary binding, so nothing is evaluated as code.
/// </summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage(
  "Naming",
  "CA1716:Identifiers should not match keywords",
  Justification = "The name is the point: When reads as a condition in XAML.")]
public static class When
{
    /// <summary>Condition; a binding to a bool or to anything with truthiness.</summary>
    public static readonly DependencyProperty ConditionProperty =
      DependencyProperty.RegisterAttached("Condition", typeof(object), typeof(When), new PropertyMetadata(null, OnChanged));

    /// <summary>Style applied while the condition is true.</summary>
    public static readonly DependencyProperty StyleProperty =
      DependencyProperty.RegisterAttached("Style", typeof(Style), typeof(When), new PropertyMetadata(null, OnChanged));

    /// <summary>Reads the condition.</summary>
    public static object? GetCondition(DependencyObject target) => target.GetValue(ConditionProperty);

    /// <summary>Sets the condition.</summary>
    public static void SetCondition(DependencyObject target, object? value) => target.SetValue(ConditionProperty, value);

    /// <summary>Reads the style.</summary>
    public static Style? GetStyle(DependencyObject target) => (Style?)target.GetValue(StyleProperty);

    /// <summary>Sets the style.</summary>
    public static void SetStyle(DependencyObject target, Style? value) => target.SetValue(StyleProperty, value);

    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        _ = args;

        if (target is not FrameworkElement element)
        {
            return;
        }

        Keel.Behaviors.BehaviorSupport.Replace(element, typeof(When), () =>
        {
            if (GetStyle(element) is not { } style)
            {
                return null;
            }

            TriggerSupport.Apply(element, style, TriggerSupport.IsOn(GetCondition(element)));
            return new Keel.Behaviors.ActionSubscription(() => TriggerSupport.Apply(element, style, active: false));
        });
    }
}
