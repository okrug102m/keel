using System.ComponentModel;
using System.Windows;

namespace Keel.Triggers;

/// <summary>
/// Applies a style while a property of the element itself has the expected value:
/// <c>keel:PropertyTrigger.Property="IsMouseOver" keel:PropertyTrigger.Equal="True"</c>. It watches the
/// property through <see cref="DependencyPropertyDescriptor"/>, so a dependency property is observed without
/// polling.
/// </summary>
public static class PropertyTrigger
{
    /// <summary>Name of the element property to watch.</summary>
    public static readonly DependencyProperty PropertyProperty =
      DependencyProperty.RegisterAttached("Property", typeof(string), typeof(PropertyTrigger), new PropertyMetadata(null, OnChanged));

    /// <summary>Expected value.</summary>
    public static readonly DependencyProperty EqualProperty =
      DependencyProperty.RegisterAttached("Equal", typeof(object), typeof(PropertyTrigger), new PropertyMetadata(null, OnChanged));

    /// <summary>Style applied while the property has the expected value.</summary>
    public static readonly DependencyProperty StyleProperty =
      DependencyProperty.RegisterAttached("Style", typeof(Style), typeof(PropertyTrigger), new PropertyMetadata(null, OnChanged));

    /// <summary>Reads the watched property name.</summary>
    public static string? GetProperty(DependencyObject target) => (string?)target.GetValue(PropertyProperty);

    /// <summary>Sets the watched property name.</summary>
    public static void SetProperty(DependencyObject target, string? value) => target.SetValue(PropertyProperty, value);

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

        Keel.Behaviors.BehaviorSupport.Replace(element, typeof(PropertyTrigger), () =>
        {
            if (GetStyle(element) is not { } style || GetProperty(element) is not { Length: > 0 } propertyName)
            {
                return null;
            }

            var descriptor = DependencyPropertyDescriptor.FromName(propertyName, element.GetType(), element.GetType());

            if (descriptor is null)
            {
                return null;
            }

            void evaluate(object? sender, EventArgs changed)
            {
                _ = sender;
                _ = changed;

                TriggerSupport.Apply(element, style, TriggerSupport.AreEqual(descriptor.GetValue(element), GetEqual(element)));
            }

            descriptor.AddValueChanged(element, evaluate);
            evaluate(element, EventArgs.Empty);

            return new Keel.Behaviors.ActionSubscription(() =>
            {
                descriptor.RemoveValueChanged(element, evaluate);
                TriggerSupport.Apply(element, style, active: false);
            });
        });
    }
}
