using System.Diagnostics.CodeAnalysis;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace Keel.Behaviors;

/// <summary>
/// Subscribes to any CLR or routed event by name and runs the command:
/// <c>&lt;Button keel:EventToCommand.Event="Click" keel:EventToCommand.Command="{Binding Select}" /&gt;</c>.
/// The handler is removed when the control leaves the visual tree.
/// </summary>
public static class EventToCommand
{
    /// <summary>Name of the event to listen to.</summary>
    public static readonly AttachedProperty<string?> EventProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, string?>("Event");

    /// <summary>Command executed when the event fires.</summary>
    public static readonly AttachedProperty<ICommand?> CommandProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, ICommand?>("Command");

    /// <summary>Parameter passed to the command; defaults to the event arguments.</summary>
    public static readonly AttachedProperty<object?> CommandParameterProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, object?>("CommandParameter");

    static EventToCommand()
    {
        EventProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
        CommandProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
    }

    /// <summary>Reads the event name.</summary>
    public static string? GetEvent(AvaloniaObject target) => target.GetValue(EventProperty);

    /// <summary>Sets the event name.</summary>
    public static void SetEvent(AvaloniaObject target, string? value) => target.SetValue(EventProperty, value);

    /// <summary>Reads the command.</summary>
    public static ICommand? GetCommand(AvaloniaObject target) => target.GetValue(CommandProperty);

    /// <summary>Sets the command.</summary>
    public static void SetCommand(AvaloniaObject target, ICommand? value) => target.SetValue(CommandProperty, value);

    /// <summary>Reads the command parameter.</summary>
    public static object? GetCommandParameter(AvaloniaObject target) => target.GetValue(CommandParameterProperty);

    /// <summary>Sets the command parameter.</summary>
    public static void SetCommandParameter(AvaloniaObject target, object? value) => target.SetValue(CommandParameterProperty, value);

    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2026",
      Justification = "The event is named in XAML; the hook reports it when a trimmed build drops the event.")]
    private static void Rewire(Control control)
    {
        BehaviorSupport.Replace(control, typeof(EventToCommand), () =>
        {
            if (GetEvent(control) is not { Length: > 0 } name || GetCommand(control) is null)
            {
                return null;
            }

            return EventHook.Subscribe(control, name, new EventForwarder(control));
        });
    }
}
