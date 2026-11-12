using System.Windows;
using System.Windows.Input;

namespace Keel.Behaviors;

/// <summary>
/// Keyboard shortcut on an element: <c>keel:KeyBinding.Gesture="Ctrl+S" keel:KeyBinding.Command="{Binding Save}"</c>.
/// The gesture is parsed by WPF, so key names and modifiers behave exactly as in input events.
/// </summary>
public static class KeyBinding
{
    /// <summary>Gesture in WPF's notation, for example <c>Ctrl+Shift+P</c>.</summary>
    public static readonly DependencyProperty GestureProperty =
      DependencyProperty.RegisterAttached("Gesture", typeof(System.Windows.Input.KeyGesture), typeof(KeyBinding), new PropertyMetadata(null, OnChanged));

    /// <summary>Command executed when the gesture matches.</summary>
    public static readonly DependencyProperty CommandProperty =
      DependencyProperty.RegisterAttached("Command", typeof(ICommand), typeof(KeyBinding), new PropertyMetadata(null, OnChanged));

    /// <summary>Parameter passed to the command; the key event arguments when not set.</summary>
    public static readonly DependencyProperty CommandParameterProperty =
      DependencyProperty.RegisterAttached("CommandParameter", typeof(object), typeof(KeyBinding), new PropertyMetadata(null));

    /// <summary>Reads the gesture.</summary>
    public static System.Windows.Input.KeyGesture? GetGesture(DependencyObject target) => (System.Windows.Input.KeyGesture?)target.GetValue(GestureProperty);

    /// <summary>Sets the gesture.</summary>
    public static void SetGesture(DependencyObject target, System.Windows.Input.KeyGesture? value) => target.SetValue(GestureProperty, value);

    /// <summary>Reads the command.</summary>
    public static ICommand? GetCommand(DependencyObject target) => (ICommand?)target.GetValue(CommandProperty);

    /// <summary>Sets the command.</summary>
    public static void SetCommand(DependencyObject target, ICommand? value) => target.SetValue(CommandProperty, value);

    /// <summary>Reads the command parameter.</summary>
    public static object? GetCommandParameter(DependencyObject target) => target.GetValue(CommandParameterProperty);

    /// <summary>Sets the command parameter.</summary>
    public static void SetCommandParameter(DependencyObject target, object? value) => target.SetValue(CommandParameterProperty, value);

    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        _ = args;

        if (target is not FrameworkElement element)
        {
            return;
        }

        BehaviorSupport.Replace(element, typeof(KeyBinding), () =>
        {
            void keyDown(object sender, KeyEventArgs keyArgs)
            {
                _ = sender;

                if (keyArgs.Handled || GetGesture(element) is not { } gesture || !gesture.Matches(element, keyArgs))
                {
                    return;
                }

                var parameter = GetCommandParameter(element) ?? keyArgs;

                if (BehaviorSupport.TryExecute(GetCommand(element), parameter))
                {
                    keyArgs.Handled = true;
                }
            }

            element.PreviewKeyDown += keyDown;
            return new ActionSubscription(() => element.PreviewKeyDown -= keyDown);
        });
    }
}
