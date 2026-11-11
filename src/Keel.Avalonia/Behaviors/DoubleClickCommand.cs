using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace Keel.Behaviors;

/// <summary>
/// Runs a command on a double click: <c>keel:DoubleClickCommand.Command="{Binding Open}"</c>. A click is
/// recognised through the click count of the pointer event, so no timers are involved.
/// </summary>
public static class DoubleClickCommand
{
    /// <summary>Command executed on a double click.</summary>
    public static readonly AttachedProperty<ICommand?> CommandProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, ICommand?>("Command");

    /// <summary>Parameter passed to the command; the data context of the control when not set.</summary>
    public static readonly AttachedProperty<object?> CommandParameterProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, object?>("CommandParameter");

    static DoubleClickCommand()
    {
        CommandProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
    }

    /// <summary>Reads the command.</summary>
    public static ICommand? GetCommand(AvaloniaObject target) => target.GetValue(CommandProperty);

    /// <summary>Sets the command.</summary>
    public static void SetCommand(AvaloniaObject target, ICommand? value) => target.SetValue(CommandProperty, value);

    /// <summary>Reads the parameter.</summary>
    public static object? GetCommandParameter(AvaloniaObject target) => target.GetValue(CommandParameterProperty);

    /// <summary>Sets the parameter.</summary>
    public static void SetCommandParameter(AvaloniaObject target, object? value) => target.SetValue(CommandParameterProperty, value);

    private static void Rewire(Control control)
    {
        BehaviorSupport.Replace(control, typeof(DoubleClickCommand), () =>
        {
            if (GetCommand(control) is null)
            {
                return null;
            }

            void pointerPressed(object? sender, PointerPressedEventArgs args)
            {
                _ = sender;

                if (args.ClickCount != 2)
                {
                    return;
                }

                var parameter = GetCommandParameter(control) ?? control.DataContext;

                if (GetCommand(control)?.CanExecute(parameter) == true)
                {
                    GetCommand(control)!.Execute(parameter);
                    args.Handled = true;
                }
            }

            control.PointerPressed += pointerPressed;
            return new ActionSubscription(() => control.PointerPressed -= pointerPressed);
        });
    }
}
