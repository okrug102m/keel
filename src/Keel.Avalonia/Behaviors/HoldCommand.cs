using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Keel.Behaviors;

/// <summary>
/// Runs one command when the pointer goes down and another when it comes back up:
/// <c>keel:HoldCommand.Command="{Binding StartRecording}"</c> with
/// <c>keel:HoldCommand.ReleaseCommand="{Binding StopRecording}"</c>. That is a push-to-talk button: work
/// starts on press and ends on release. The handlers are removed when the control leaves the visual tree,
/// and the press is not marked handled, so a list still selects its row.
/// </summary>
public static class HoldCommand
{
    /// <summary>Command executed when the pointer goes down.</summary>
    public static readonly AttachedProperty<ICommand?> CommandProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, ICommand?>("Command");

    /// <summary>Command executed when the pointer comes back up.</summary>
    public static readonly AttachedProperty<ICommand?> ReleaseCommandProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, ICommand?>("ReleaseCommand");

    /// <summary>Parameter passed to both commands; defaults to the data context of the control.</summary>
    public static readonly AttachedProperty<object?> CommandParameterProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, object?>("CommandParameter");

    static HoldCommand()
    {
        CommandProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
        ReleaseCommandProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
    }

    /// <summary>Reads the press command.</summary>
    public static ICommand? GetCommand(AvaloniaObject target) => target.GetValue(CommandProperty);

    /// <summary>Sets the press command.</summary>
    public static void SetCommand(AvaloniaObject target, ICommand? value) => target.SetValue(CommandProperty, value);

    /// <summary>Reads the release command.</summary>
    public static ICommand? GetReleaseCommand(AvaloniaObject target) => target.GetValue(ReleaseCommandProperty);

    /// <summary>Sets the release command.</summary>
    public static void SetReleaseCommand(AvaloniaObject target, ICommand? value) => target.SetValue(ReleaseCommandProperty, value);

    /// <summary>Reads the command parameter.</summary>
    public static object? GetCommandParameter(AvaloniaObject target) => target.GetValue(CommandParameterProperty);

    /// <summary>Sets the command parameter.</summary>
    public static void SetCommandParameter(AvaloniaObject target, object? value) => target.SetValue(CommandParameterProperty, value);

    private static void Rewire(Control control)
    {
        BehaviorSupport.Replace(control, typeof(HoldCommand), () =>
        {
            if (GetCommand(control) == null && GetReleaseCommand(control) == null)
            {
                return null;
            }

            void pressed(object? sender, PointerPressedEventArgs args)
            {
                _ = sender;
                _ = args;

                Execute(control, GetCommand(control));
            }

            void released(object? sender, PointerReleasedEventArgs args)
            {
                _ = sender;
                _ = args;

                Execute(control, GetReleaseCommand(control));
            }

            control.AddHandler(InputElement.PointerPressedEvent, pressed, RoutingStrategies.Bubble);
            control.AddHandler(InputElement.PointerReleasedEvent, released, RoutingStrategies.Bubble);

            return new ActionSubscription(() =>
            {
                control.RemoveHandler(InputElement.PointerPressedEvent, pressed);
                control.RemoveHandler(InputElement.PointerReleasedEvent, released);
            });
        });
    }

    private static void Execute(Control control, ICommand? command)
    {
        var parameter = GetCommandParameter(control) ?? control.DataContext;

        if (command?.CanExecute(parameter) == true)
        {
            command.Execute(parameter);
        }
    }
}
