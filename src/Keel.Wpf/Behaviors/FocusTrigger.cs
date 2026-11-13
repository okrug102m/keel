using System.Windows;
using System.Windows.Controls;

namespace Keel.Behaviors;

/// <summary>
/// Focuses the control every time the bound counter changes:
/// <c>keel:FocusTrigger.Value="{Binding FocusRequest}"</c>. A view model bumps the counter instead of setting a
/// flag back to <c>false</c>, so the focus returns on each new event (a new message, a failed send).
/// </summary>
/// <remarks>
/// Zero and negative values are ignored, which keeps the initial binding from stealing the focus. When the
/// control is not loaded yet, the focus is moved once it loads.
/// </remarks>
public static class FocusTrigger
{
    /// <summary>Counter that moves the focus on every change.</summary>
    public static readonly DependencyProperty ValueProperty =
      DependencyProperty.RegisterAttached("Value", typeof(int), typeof(FocusTrigger), new PropertyMetadata(0, OnChanged));

    /// <summary>Reads the counter.</summary>
    public static int GetValue(DependencyObject target) => (int)target.GetValue(ValueProperty);

    /// <summary>Sets the counter.</summary>
    public static void SetValue(DependencyObject target, int value) => target.SetValue(ValueProperty, value);

    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not Control control || (int)args.NewValue <= 0)
        {
            return;
        }

        if (!control.IsLoaded)
        {
            void focusOnLoad(object sender, RoutedEventArgs args)
            {
                _ = sender;
                _ = args;

                control.Loaded -= focusOnLoad;
                _ = control.Focus();
            }

            control.Loaded += focusOnLoad;
            return;
        }

        _ = control.Focus();
    }
}
