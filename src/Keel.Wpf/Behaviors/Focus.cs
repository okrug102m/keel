using System.Windows;

namespace Keel.Behaviors;

/// <summary>
/// Focuses the element once it is loaded: <c>keel:Focus.OnAttach="True"</c>, the usual way to put the caret
/// into the first field without code-behind.
/// </summary>
public static class Focus
{
    /// <summary>Focus the element when it is loaded.</summary>
    public static readonly DependencyProperty OnAttachProperty =
      DependencyProperty.RegisterAttached("OnAttach", typeof(bool), typeof(Focus), new PropertyMetadata(false, OnChanged));

    /// <summary>Reads the flag.</summary>
    public static bool GetOnAttach(DependencyObject target) => (bool)target.GetValue(OnAttachProperty);

    /// <summary>Sets the flag.</summary>
    public static void SetOnAttach(DependencyObject target, bool value) => target.SetValue(OnAttachProperty, value);

    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not FrameworkElement element)
        {
            return;
        }

        BehaviorSupport.Replace(element, typeof(Focus), () =>
        {
            if (args.NewValue is not true)
            {
                return null;
            }

            void loaded(object sender, RoutedEventArgs eventArgs)
            {
                _ = sender;
                _ = eventArgs;

                element.Loaded -= loaded;
                _ = element.Focus();
            }

            element.Loaded += loaded;
            return new ActionSubscription(() => element.Loaded -= loaded);
        });
    }
}
