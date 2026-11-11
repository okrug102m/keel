using System.Windows;
using System.Windows.Input;

namespace Keel.Behaviors;

/// <summary>
/// Runs a command when Enter is pressed: <c>keel:EnterKeyCommand.Command="{Binding Search}"</c>.
/// </summary>
public static class EnterKeyCommand
{
    /// <summary>Command executed on Enter.</summary>
    public static readonly DependencyProperty CommandProperty =
      DependencyProperty.RegisterAttached("Command", typeof(ICommand), typeof(EnterKeyCommand), new PropertyMetadata(null, OnChanged));

    /// <summary>Parameter passed to the command; the text of a text box when not set.</summary>
    public static readonly DependencyProperty CommandParameterProperty =
      DependencyProperty.RegisterAttached("CommandParameter", typeof(object), typeof(EnterKeyCommand), new PropertyMetadata(null));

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

        BehaviorSupport.Replace(element, typeof(EnterKeyCommand), () =>
        {
            void keyDown(object sender, KeyEventArgs keyArgs)
            {
                _ = sender;

                if (keyArgs.Key != Key.Enter || keyArgs.Handled)
                {
                    return;
                }

                var parameter = GetCommandParameter(element) ?? (element as System.Windows.Controls.TextBox)?.Text;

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
