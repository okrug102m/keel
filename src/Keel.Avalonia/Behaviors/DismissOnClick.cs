using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Keel.Behaviors;

/// <summary>
/// Runs a command when the user presses anywhere outside the control:
/// <c>keel:DismissOnClick.Command="{Binding CloseCommand}"</c>. That is how a popup, a menu or an
/// autocomplete list closes on an outside click. The handler sits on the top level in the tunnel phase, so
/// it sees the press before it reaches its target; an inside press is ignored and left to the control.
/// </summary>
public static class DismissOnClick
{
    /// <summary>Command executed by a press outside the control.</summary>
    public static readonly AttachedProperty<ICommand?> CommandProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, ICommand?>("Command");

    /// <summary>Parameter passed to the command; defaults to the data context of the control.</summary>
    public static readonly AttachedProperty<object?> CommandParameterProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, object?>("CommandParameter");

    static DismissOnClick()
    {
        CommandProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
    }

    /// <summary>Reads the command.</summary>
    public static ICommand? GetCommand(AvaloniaObject target) => target.GetValue(CommandProperty);

    /// <summary>Sets the command.</summary>
    public static void SetCommand(AvaloniaObject target, ICommand? value) => target.SetValue(CommandProperty, value);

    /// <summary>Reads the command parameter.</summary>
    public static object? GetCommandParameter(AvaloniaObject target) => target.GetValue(CommandParameterProperty);

    /// <summary>Sets the command parameter.</summary>
    public static void SetCommandParameter(AvaloniaObject target, object? value) => target.SetValue(CommandParameterProperty, value);

    private static void Rewire(Control control)
    {
        BehaviorSupport.Replace(control, typeof(DismissOnClick), () =>
        {
            if (GetCommand(control) is null)
            {
                return null;
            }

            TopLevel? top = null;

            void pressed(object? sender, PointerPressedEventArgs args)
            {
                _ = sender;

                var inside = new Rect(control.Bounds.Size).Contains(args.GetPosition(control));

                if (!inside)
                {
                    Execute(control);
                }
            }

            void attach()
            {
                if (top is not null)
                {
                    return;
                }

                top = TopLevel.GetTopLevel(control);

                // Tunnel: a click outside has to close the popup before the element under the cursor receives it.
                top?.AddHandler(InputElement.PointerPressedEvent, pressed, RoutingStrategies.Tunnel, handledEventsToo: true);
            }

            void detach()
            {
                top?.RemoveHandler(InputElement.PointerPressedEvent, pressed);
                top = null;
            }

            void onAttached(object? sender, VisualTreeAttachmentEventArgs args)
            {
                _ = sender;
                _ = args;

                attach();
            }

            void onDetached(object? sender, VisualTreeAttachmentEventArgs args)
            {
                _ = sender;
                _ = args;

                detach();
            }

            control.AttachedToVisualTree += onAttached;
            control.DetachedFromVisualTree += onDetached;
            attach();

            return new ActionSubscription(() =>
            {
                detach();
                control.AttachedToVisualTree -= onAttached;
                control.DetachedFromVisualTree -= onDetached;
            });
        });
    }

    private static void Execute(Control control)
    {
        var command = GetCommand(control);
        var parameter = GetCommandParameter(control) ?? control.DataContext;

        if (command?.CanExecute(parameter) == true)
        {
            command.Execute(parameter);
        }
    }
}
