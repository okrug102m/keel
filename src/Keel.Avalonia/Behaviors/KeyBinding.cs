using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace Keel.Behaviors;

/// <summary>
/// Keyboard shortcut on a control: <c>keel:KeyBinding.Gesture="Ctrl+S" keel:KeyBinding.Command="{Binding Save}"</c>.
/// The gesture is parsed by Avalonia, so key names and modifiers behave exactly as in input events.
/// </summary>
public static class KeyBinding
{
    /// <summary>Gesture in Avalonia's notation, for example <c>Ctrl+Shift+P</c>.</summary>
    public static readonly AttachedProperty<Avalonia.Input.KeyGesture?> GestureProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, Avalonia.Input.KeyGesture?>("Gesture");

    /// <summary>Command executed when the gesture matches.</summary>
    public static readonly AttachedProperty<ICommand?> CommandProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, ICommand?>("Command");

    /// <summary>Parameter passed to the command; the key event arguments when not set.</summary>
    public static readonly AttachedProperty<object?> CommandParameterProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, object?>("CommandParameter");

    static KeyBinding()
    {
        GestureProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
        CommandProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
    }

    /// <summary>Reads the gesture.</summary>
    public static Avalonia.Input.KeyGesture? GetGesture(AvaloniaObject target) => target.GetValue(GestureProperty);

    /// <summary>Sets the gesture.</summary>
    public static void SetGesture(AvaloniaObject target, Avalonia.Input.KeyGesture? value) =>
      target.SetValue(GestureProperty, value);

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
        BehaviorSupport.Replace(control, typeof(KeyBinding), () =>
        {
            if (GetGesture(control) is not { } gesture || GetCommand(control) is null)
            {
                return null;
            }

            void keyDown(object? sender, KeyEventArgs args)
            {
                if (args.Handled || !gesture.Matches(args))
                {
                    return;
                }

                var parameter = GetCommandParameter(control) ?? args;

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
