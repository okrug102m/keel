using System.Windows;

namespace Keel.Triggers;

/// <summary>
/// Applies a style when several bound conditions hold at once:
/// <c>keel:MultiDataTrigger.First="{Binding IsDirty}" keel:MultiDataTrigger.Second="{Binding IsValid}"</c>.
/// </summary>
public static class MultiDataTrigger
{
    /// <summary>First condition.</summary>
    public static readonly DependencyProperty FirstProperty =
      DependencyProperty.RegisterAttached("First", typeof(object), typeof(MultiDataTrigger), new PropertyMetadata(null, OnChanged));

    /// <summary>Second condition.</summary>
    public static readonly DependencyProperty SecondProperty =
      DependencyProperty.RegisterAttached("Second", typeof(object), typeof(MultiDataTrigger), new PropertyMetadata(null, OnChanged));

    /// <summary>Third, optional condition.</summary>
    public static readonly DependencyProperty ThirdProperty =
      DependencyProperty.RegisterAttached("Third", typeof(object), typeof(MultiDataTrigger), new PropertyMetadata(null, OnChanged));

    /// <summary>Style applied while every condition is on.</summary>
    public static readonly DependencyProperty StyleProperty =
      DependencyProperty.RegisterAttached("Style", typeof(Style), typeof(MultiDataTrigger), new PropertyMetadata(null, OnChanged));

    /// <summary>Reads the first condition.</summary>
    public static object? GetFirst(DependencyObject target) => target.GetValue(FirstProperty);

    /// <summary>Sets the first condition.</summary>
    public static void SetFirst(DependencyObject target, object? value) => target.SetValue(FirstProperty, value);

    /// <summary>Reads the second condition.</summary>
    public static object? GetSecond(DependencyObject target) => target.GetValue(SecondProperty);

    /// <summary>Sets the second condition.</summary>
    public static void SetSecond(DependencyObject target, object? value) => target.SetValue(SecondProperty, value);

    /// <summary>Reads the third condition.</summary>
    public static object? GetThird(DependencyObject target) => target.GetValue(ThirdProperty);

    /// <summary>Sets the third condition.</summary>
    public static void SetThird(DependencyObject target, object? value) => target.SetValue(ThirdProperty, value);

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

        Keel.Behaviors.BehaviorSupport.Replace(element, typeof(MultiDataTrigger), () =>
        {
            if (GetStyle(element) is not { } style)
            {
                return null;
            }

            var active = TriggerSupport.IsOn(GetFirst(element))
              && TriggerSupport.IsOn(GetSecond(element))
              && (GetThird(element) is null || TriggerSupport.IsOn(GetThird(element)));

            TriggerSupport.Apply(element, style, active);
            return new Keel.Behaviors.ActionSubscription(() => TriggerSupport.Apply(element, style, active: false));
        });
    }
}
