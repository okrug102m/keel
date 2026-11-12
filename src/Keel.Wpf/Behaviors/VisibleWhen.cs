using System.Windows;

namespace Keel.Behaviors;

/// <summary>
/// Shows a control only while the condition holds: <c>keel:VisibleWhen.Value="{Binding IsReady}"</c>.
/// </summary>
public static class VisibleWhen
{
    /// <summary>Condition that makes the control visible.</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
      "Value",
      typeof(bool),
      typeof(VisibleWhen),
      new PropertyMetadata(true, OnValueChanged));

    /// <summary>Reads the condition.</summary>
    public static bool GetValue(DependencyObject target) => (bool)target.GetValue(ValueProperty);

    /// <summary>Sets the condition.</summary>
    public static void SetValue(DependencyObject target, bool value) => target.SetValue(ValueProperty, value);

    private static void OnValueChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is UIElement element)
        {
            element.Visibility = args.NewValue is true ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
