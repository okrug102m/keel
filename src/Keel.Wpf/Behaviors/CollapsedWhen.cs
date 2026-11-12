using System.Windows;

namespace Keel.Behaviors;

/// <summary>
/// Hides a control while the condition holds, the inverse of <see cref="VisibleWhen"/>:
/// <c>keel:CollapsedWhen.Value="{Binding IsEmpty}"</c>.
/// </summary>
public static class CollapsedWhen
{
    /// <summary>Condition that hides the control.</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
      "Value",
      typeof(bool),
      typeof(CollapsedWhen),
      new PropertyMetadata(false, OnValueChanged));

    /// <summary>Reads the condition.</summary>
    public static bool GetValue(DependencyObject target) => (bool)target.GetValue(ValueProperty);

    /// <summary>Sets the condition.</summary>
    public static void SetValue(DependencyObject target, bool value) => target.SetValue(ValueProperty, value);

    private static void OnValueChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is UIElement element)
        {
            element.Visibility = args.NewValue is true ? Visibility.Collapsed : Visibility.Visible;
        }
    }
}
