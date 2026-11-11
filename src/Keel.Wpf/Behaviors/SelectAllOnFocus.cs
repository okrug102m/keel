using System.Windows;
using System.Windows.Controls;

namespace Keel.Behaviors;

/// <summary>
/// Selects the whole text when the box gets keyboard focus:
/// <c>&lt;TextBox keel:SelectAllOnFocus.Enabled="True" /&gt;</c>.
/// </summary>
public static class SelectAllOnFocus
{
    /// <summary>Turns the selection on focus on.</summary>
    public static readonly DependencyProperty EnabledProperty =
      DependencyProperty.RegisterAttached("Enabled", typeof(bool), typeof(SelectAllOnFocus), new PropertyMetadata(false, OnChanged));

    /// <summary>Reads the flag.</summary>
    public static bool GetEnabled(DependencyObject target) => (bool)target.GetValue(EnabledProperty);

    /// <summary>Sets the flag.</summary>
    public static void SetEnabled(DependencyObject target, bool value) => target.SetValue(EnabledProperty, value);

    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not TextBox box)
        {
            return;
        }

        BehaviorSupport.Replace(box, typeof(SelectAllOnFocus), () =>
        {
            if (args.NewValue is not true)
            {
                return null;
            }

            void focused(object sender, RoutedEventArgs eventArgs)
            {
                _ = sender;
                _ = eventArgs;

                box.SelectAll();
            }

            box.GotKeyboardFocus += focused;
            return new ActionSubscription(() => box.GotKeyboardFocus -= focused);
        });
    }
}
