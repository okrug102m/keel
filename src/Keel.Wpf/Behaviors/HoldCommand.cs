using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Keel.Behaviors;

/// <summary>
/// Runs one command when the left mouse button goes down and another when it comes back up:
/// <c>keel:HoldCommand.Command="{Binding StartRecording}"</c> with
/// <c>keel:HoldCommand.ReleaseCommand="{Binding StopRecording}"</c>. That is a push-to-talk button: work
/// starts on press and ends on release. The handlers are removed when the control leaves the visual tree,
/// and the press is not marked handled, so a list still selects its row.
/// </summary>
public static class HoldCommand
{
    /// <summary>Command executed when the left button goes down.</summary>
    public static readonly DependencyProperty CommandProperty =
      DependencyProperty.RegisterAttached("Command", typeof(ICommand), typeof(HoldCommand), new PropertyMetadata(null, OnChanged));

    /// <summary>Command executed when the left button comes back up.</summary>
    public static readonly DependencyProperty ReleaseCommandProperty =
      DependencyProperty.RegisterAttached("ReleaseCommand", typeof(ICommand), typeof(HoldCommand), new PropertyMetadata(null, OnChanged));

    /// <summary>Parameter passed to both commands; defaults to the data context of the control.</summary>
    public static readonly DependencyProperty CommandParameterProperty =
      DependencyProperty.RegisterAttached("CommandParameter", typeof(object), typeof(HoldCommand), new PropertyMetadata(null));

    /// <summary>Reads the press command.</summary>
    public static ICommand? GetCommand(DependencyObject target) => (ICommand?)target.GetValue(CommandProperty);

    /// <summary>Sets the press command.</summary>
    public static void SetCommand(DependencyObject target, ICommand? value) => target.SetValue(CommandProperty, value);

    /// <summary>Reads the release command.</summary>
    public static ICommand? GetReleaseCommand(DependencyObject target) => (ICommand?)target.GetValue(ReleaseCommandProperty);

    /// <summary>Sets the release command.</summary>
    public static void SetReleaseCommand(DependencyObject target, ICommand? value) => target.SetValue(ReleaseCommandProperty, value);

    /// <summary>Reads the command parameter.</summary>
    public static object? GetCommandParameter(DependencyObject target) => target.GetValue(CommandParameterProperty);

    /// <summary>Sets the command parameter.</summary>
    public static void SetCommandParameter(DependencyObject target, object? value) => target.SetValue(CommandParameterProperty, value);

    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not Control control)
        {
            return;
        }

        BehaviorSupport.Replace(control, typeof(HoldCommand), () =>
        {
            if (GetCommand(control) == null && GetReleaseCommand(control) == null)
            {
                return null;
            }

            void pressed(object sender, MouseButtonEventArgs args)
            {
                _ = sender;

                Execute(control, GetCommand(control));
                _ = args;
            }

            void released(object sender, MouseButtonEventArgs args)
            {
                _ = sender;

                Execute(control, GetReleaseCommand(control));
                _ = args;
            }

            control.MouseLeftButtonDown += pressed;
            control.MouseLeftButtonUp += released;

            return new ActionSubscription(() =>
            {
                control.MouseLeftButtonDown -= pressed;
                control.MouseLeftButtonUp -= released;
            });
        });
    }

    private static void Execute(FrameworkElement control, ICommand? command)
    {
        var parameter = GetCommandParameter(control) ?? control.DataContext;

        if (command?.CanExecute(parameter) == true)
        {
            command.Execute(parameter);
        }
    }
}
