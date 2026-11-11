using System.Windows;

namespace Keel.Triggers;

/// <summary>
/// Applies a style while a bound value equals the expected one:
/// <c>&lt;Border keel:DataTrigger.Value="{Binding State}" keel:DataTrigger.Equal="Failed"
/// keel:DataTrigger.Style="{StaticResource FailedBorder}" /&gt;</c>.
/// </summary>
public static class DataTrigger
{
    /// <summary>Bound value to compare.</summary>
    public static readonly DependencyProperty ValueProperty =
      DependencyProperty.RegisterAttached("Value", typeof(object), typeof(DataTrigger), new PropertyMetadata(null, OnChanged));

    /// <summary>Expected value; comparison uses <see cref="object.Equals(object?, object?)"/> and the string form.</summary>
    public static readonly DependencyProperty EqualProperty =
      DependencyProperty.RegisterAttached("Equal", typeof(object), typeof(DataTrigger), new PropertyMetadata(null, OnChanged));

    /// <summary>Style applied while the values are equal.</summary>
    public static readonly DependencyProperty StyleProperty =
      DependencyProperty.RegisterAttached("Style", typeof(Style), typeof(DataTrigger), new PropertyMetadata(null, OnChanged));

    /// <summary>Reads the bound value.</summary>
    public static object? GetValue(DependencyObject target) => target.GetValue(ValueProperty);

    /// <summary>Sets the bound value.</summary>
    public static void SetValue(DependencyObject target, object? value) => target.SetValue(ValueProperty, value);

    /// <summary>Reads the expected value.</summary>
    public static object? GetEqual(DependencyObject target) => target.GetValue(EqualProperty);

    /// <summary>Sets the expected value.</summary>
    public static void SetEqual(DependencyObject target, object? value) => target.SetValue(EqualProperty, value);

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

        Keel.Behaviors.BehaviorSupport.Replace(element, typeof(DataTrigger), () =>
        {
            if (GetStyle(element) is not { } style)
            {
                return null;
            }

            TriggerSupport.Apply(element, style, TriggerSupport.AreEqual(GetValue(element), GetEqual(element)));
            return new Keel.Behaviors.ActionSubscription(() => TriggerSupport.Apply(element, style, active: false));
        });
    }
}
