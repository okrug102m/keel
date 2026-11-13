using System.Windows;
using System.Windows.Input;

namespace Keel.Behaviors;

/// <summary>
/// Runs a command when the user presses anywhere outside the control:
/// <c>keel:DismissOnClick.Command="{Binding CloseCommand}"</c>. That is how a popup, a menu or an
/// autocomplete list closes on an outside click. The handler sits on the window in the preview phase, so it
/// sees the press before it reaches its target; an inside press is ignored and left to the control.
/// </summary>
public static class DismissOnClick
{
    /// <summary>Command executed by a press outside the control.</summary>
    public static readonly DependencyProperty CommandProperty =
      DependencyProperty.RegisterAttached("Command", typeof(ICommand), typeof(DismissOnClick), new PropertyMetadata(null, OnChanged));

    /// <summary>Parameter passed to the command; defaults to the data context of the control.</summary>
    public static readonly DependencyProperty CommandParameterProperty =
      DependencyProperty.RegisterAttached("CommandParameter", typeof(object), typeof(DismissOnClick), new PropertyMetadata(null));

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
        if (target is not FrameworkElement element)
        {
            return;
        }

        BehaviorSupport.Replace(element, typeof(DismissOnClick), () =>
        {
            if (GetCommand(element) == null)
            {
                return null;
            }

            Window? window = null;

            void pressed(object sender, MouseButtonEventArgs args)
            {
                _ = sender;

                var inside = new Rect(element.RenderSize).Contains(args.GetPosition(element));

                if (!inside)
                {
                    Execute(element);
                }
            }

            void attach()
            {
                if (window != null)
                {
                    return;
                }

                window = Window.GetWindow(element);

                // Preview: нажатие снаружи должно закрыть попап до того, как его получит элемент под курсором.
                if (window != null)
                {
                    window.PreviewMouseDown += pressed;
                }
            }

            void detach()
            {
                if (window != null)
                {
                    window.PreviewMouseDown -= pressed;
                    window = null;
                }
            }

            void onLoaded(object sender, RoutedEventArgs args)
            {
                _ = sender;
                _ = args;

                attach();
            }

            void onUnloaded(object sender, RoutedEventArgs args)
            {
                _ = sender;
                _ = args;

                detach();
            }

            element.Loaded += onLoaded;
            element.Unloaded += onUnloaded;
            attach();

            return new ActionSubscription(() =>
            {
                detach();
                element.Loaded -= onLoaded;
                element.Unloaded -= onUnloaded;
            });
        });
    }

    private static void Execute(FrameworkElement element)
    {
        var command = GetCommand(element);
        var parameter = GetCommandParameter(element) ?? element.DataContext;

        if (command?.CanExecute(parameter) == true)
        {
            command.Execute(parameter);
        }
    }
}
