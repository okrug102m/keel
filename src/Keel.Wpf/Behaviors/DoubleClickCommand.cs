using System.Windows;
using System.Windows.Input;

namespace Keel.Behaviors;

/// <summary>
/// Runs a command on a double click: <c>keel:DoubleClickCommand.Command="{Binding Open}"</c>.
/// </summary>
public static class DoubleClickCommand
{
    /// <summary>Command executed on a double click.</summary>
    public static readonly DependencyProperty CommandProperty =
      DependencyProperty.RegisterAttached("Command", typeof(ICommand), typeof(DoubleClickCommand), new PropertyMetadata(null, OnChanged));

    /// <summary>Parameter passed to the command; the data context of the element when not set.</summary>
    public static readonly DependencyProperty CommandParameterProperty =
      DependencyProperty.RegisterAttached("CommandParameter", typeof(object), typeof(DoubleClickCommand), new PropertyMetadata(null));

    /// <summary>Reads the command.</summary>
    public static ICommand? GetCommand(DependencyObject target) => (ICommand?)target.GetValue(CommandProperty);

    /// <summary>Sets the command.</summary>
    public static void SetCommand(DependencyObject target, ICommand? value) => target.SetValue(CommandProperty, value);

    /// <summary>Reads the parameter.</summary>
    public static object? GetCommandParameter(DependencyObject target) => target.GetValue(CommandParameterProperty);

    /// <summary>Sets the parameter.</summary>
    public static void SetCommandParameter(DependencyObject target, object? value) => target.SetValue(CommandParameterProperty, value);

    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        _ = args;

        if (target is not FrameworkElement element)
        {
            return;
        }

        BehaviorSupport.Replace(element, typeof(DoubleClickCommand), () =>
        {
            void mouseDown(object sender, MouseButtonEventArgs mouseArgs)
            {
                _ = sender;

                if (mouseArgs.ClickCount != 2)
                {
                    return;
                }

                var parameter = GetCommandParameter(element) ?? element.DataContext;

                if (BehaviorSupport.TryExecute(GetCommand(element), parameter))
                {
                    mouseArgs.Handled = true;
                }
            }

            element.MouseLeftButtonDown += mouseDown;
            return new ActionSubscription(() => element.MouseLeftButtonDown -= mouseDown);
        });
    }
}
