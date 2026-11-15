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
/// starts on the primary button and ends on release, even when the pointer has left the control, because the
/// control holds the pointer while the work runs; a pointer taken away by something else ends the work too.
/// The handlers are removed when the control leaves the visual tree, and the press is not marked handled, so a
/// list still selects its row.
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
            if (GetCommand(control) is null && GetReleaseCommand(control) is null)
            {
                return null;
            }

            var held = false;

            void pressed(object? sender, PointerPressedEventArgs args)
            {
                _ = sender;

                // A push-to-talk control belongs to the primary button: a right click opens a menu, it does not
                // start recording.
                if (!args.GetCurrentPoint(control).Properties.IsLeftButtonPressed)
                {
                    return;
                }

                held = true;

                // The release must come back even when the pointer leaves the control, or the work never stops.
                // A control that captured the pointer itself (a Button) keeps it: its release still bubbles here.
                if (GetReleaseCommand(control) is not null && args.Pointer.Captured is null)
                {
                    args.Pointer.Capture(control);
                }

                Execute(control, GetCommand(control));
            }

            void released(object? sender, PointerReleasedEventArgs args)
            {
                _ = sender;

                if (!held)
                {
                    return;
                }

                held = false;

                if (ReferenceEquals(args.Pointer.Captured, control))
                {
                    args.Pointer.Capture(null);
                }

                Execute(control, GetReleaseCommand(control));
            }

            void lost(object? sender, PointerCaptureLostEventArgs args)
            {
                _ = sender;
                _ = args;

                // The pointer was taken by something else while the work was running: stop it.
                if (!held)
                {
                    return;
                }

                held = false;
                Execute(control, GetReleaseCommand(control));
            }

            control.AddHandler(InputElement.PointerPressedEvent, pressed, RoutingStrategies.Bubble);
            control.AddHandler(InputElement.PointerReleasedEvent, released, RoutingStrategies.Bubble);
            control.AddHandler(InputElement.PointerCaptureLostEvent, lost, RoutingStrategies.Bubble);

            return new ActionSubscription(() =>
            {
                control.RemoveHandler(InputElement.PointerPressedEvent, pressed);
                control.RemoveHandler(InputElement.PointerReleasedEvent, released);
                control.RemoveHandler(InputElement.PointerCaptureLostEvent, lost);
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
