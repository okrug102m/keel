using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace Keel.Behaviors;

/// <summary>
/// Runs a command when Enter is pressed in the control:
/// <c>&lt;TextBox keel:EnterKeyCommand.Command="{Binding Search}" /&gt;</c>. Shift+Enter is left to the control,
/// so a multi-line box still inserts a newline.
/// </summary>
public static class EnterKeyCommand
{
    /// <summary>Command executed on Enter.</summary>
    public static readonly AttachedProperty<ICommand?> CommandProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, ICommand?>("Command");

    /// <summary>Parameter passed to the command; the text of a text box when not set.</summary>
    public static readonly AttachedProperty<object?> CommandParameterProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, object?>("CommandParameter");

    static EnterKeyCommand()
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
        BehaviorSupport.Replace(control, typeof(EnterKeyCommand), () =>
        {
            if (GetCommand(control) is null)
            {
                return null;
            }

            void keyDown(object? sender, KeyEventArgs args)
            {
                if (args.Handled || args.Key != Key.Enter || args.KeyModifiers.HasFlag(KeyModifiers.Shift))
                {
                    return;
                }

                var parameter = GetCommandParameter(control) ?? (control as TextBox)?.Text;

                if (GetCommand(control)?.CanExecute(parameter) == true)
                {
                    GetCommand(control)!.Execute(parameter);
                    args.Handled = true;
                }
            }

            control.KeyDown += keyDown;
            return new ActionSubscription(() => control.KeyDown -= keyDown);
        });
    }
}
