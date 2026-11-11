using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace Keel.Behaviors;

/// <summary>
/// Runs a command after the mouse button has been held down for <c>Delay</c> milliseconds:
/// <c>keel:LongPressCommand.Command="{Binding Pin}" keel:LongPressCommand.Delay="600"</c>. Releasing early
/// cancels the command, so a normal click never runs it.
/// </summary>
public static class LongPressCommand
{
    /// <summary>Command executed after the delay.</summary>
    public static readonly DependencyProperty CommandProperty =
      DependencyProperty.RegisterAttached("Command", typeof(ICommand), typeof(LongPressCommand), new PropertyMetadata(null, OnChanged));

    /// <summary>How long the button must stay down, in milliseconds; 500 by default.</summary>
    public static readonly DependencyProperty DelayProperty =
      DependencyProperty.RegisterAttached("Delay", typeof(int), typeof(LongPressCommand), new PropertyMetadata(500, OnChanged));

    /// <summary>Parameter passed to the command; the data context of the element when not set.</summary>
    public static readonly DependencyProperty CommandParameterProperty =
      DependencyProperty.RegisterAttached("CommandParameter", typeof(object), typeof(LongPressCommand), new PropertyMetadata(null));

    /// <summary>Reads the command.</summary>
    public static ICommand? GetCommand(DependencyObject target) => (ICommand?)target.GetValue(CommandProperty);

    /// <summary>Sets the command.</summary>
    public static void SetCommand(DependencyObject target, ICommand? value) => target.SetValue(CommandProperty, value);

    /// <summary>Reads the delay.</summary>
    public static int GetDelay(DependencyObject target) => (int)target.GetValue(DelayProperty);

    /// <summary>Sets the delay.</summary>
    public static void SetDelay(DependencyObject target, int value) => target.SetValue(DelayProperty, value);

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

        BehaviorSupport.Replace(element, typeof(LongPressCommand), () =>
        {
            if (GetCommand(element) is null)
            {
                return null;
            }

            DispatcherTimer? timer = null;

            void stop()
            {
                timer?.Stop();
                timer = null;
            }

            void down(object sender, MouseButtonEventArgs mouseArgs)
            {
                _ = sender;
                _ = mouseArgs;

                stop();

                timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Math.Max(GetDelay(element), 1)) };

                timer.Tick += (_, _) =>
                {
                    stop();

                    var parameter = GetCommandParameter(element) ?? element.DataContext;

                    _ = BehaviorSupport.TryExecute(GetCommand(element), parameter);
                };

                timer.Start();
            }

            void up(object sender, MouseButtonEventArgs mouseArgs)
            {
                _ = sender;
                _ = mouseArgs;

                stop();
            }

            void lost(object sender, MouseEventArgs mouseArgs)
            {
                _ = sender;
                _ = mouseArgs;

                stop();
            }

            element.PreviewMouseLeftButtonDown += down;
            element.PreviewMouseLeftButtonUp += up;
            element.LostMouseCapture += lost;

            return new ActionSubscription(() =>
            {
                element.PreviewMouseLeftButtonDown -= down;
                element.PreviewMouseLeftButtonUp -= up;
                element.LostMouseCapture -= lost;
                stop();
            });
        });
    }
}
