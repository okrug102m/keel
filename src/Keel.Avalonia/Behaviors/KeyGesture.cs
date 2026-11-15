using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Keel.Abstractions;

namespace Keel.Behaviors;

/// <summary>
/// Keyboard shortcut described by a key, its modifiers and the reach:
/// <c>keel:KeyGesture.Key="S" keel:KeyGesture.Modifiers="Ctrl" keel:KeyGesture.Command="{Binding Save}"</c>.
/// </summary>
/// <remarks>
/// The shortcut works inside the control or the window it is attached to; there are no global hotkeys and no
/// built-in combinations, so nothing is intercepted that the application did not ask for.
/// </remarks>
public static class KeyGesture
{
    /// <summary>Key name, for example <c>S</c> or <c>F5</c>.</summary>
    public static readonly AttachedProperty<string?> KeyProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, string?>("Key");

    /// <summary>Modifiers separated by <c>+</c>, for example <c>Ctrl+Shift</c>.</summary>
    public static readonly AttachedProperty<string?> ModifiersProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, string?>("Modifiers");

    /// <summary>Command executed when the key and the modifiers match.</summary>
    public static readonly AttachedProperty<ICommand?> CommandProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, ICommand?>("Command");

    /// <summary>Where the shortcut is listened to.</summary>
    public static readonly AttachedProperty<KeyGestureScope> ScopeProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, KeyGestureScope>("Scope");

    static KeyGesture()
    {
        KeyProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
        ModifiersProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
        CommandProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
        ScopeProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
    }

    /// <summary>Reads the key name.</summary>
    public static string? GetKey(AvaloniaObject target) => target.GetValue(KeyProperty);

    /// <summary>Sets the key name.</summary>
    public static void SetKey(AvaloniaObject target, string? value) => target.SetValue(KeyProperty, value);

    /// <summary>Reads the modifiers.</summary>
    public static string? GetModifiers(AvaloniaObject target) => target.GetValue(ModifiersProperty);

    /// <summary>Sets the modifiers.</summary>
    public static void SetModifiers(AvaloniaObject target, string? value) => target.SetValue(ModifiersProperty, value);

    /// <summary>Reads the command.</summary>
    public static ICommand? GetCommand(AvaloniaObject target) => target.GetValue(CommandProperty);

    /// <summary>Sets the command.</summary>
    public static void SetCommand(AvaloniaObject target, ICommand? value) => target.SetValue(CommandProperty, value);

    /// <summary>Reads the scope.</summary>
    public static KeyGestureScope GetScope(AvaloniaObject target) => target.GetValue(ScopeProperty);

    /// <summary>Sets the scope.</summary>
    public static void SetScope(AvaloniaObject target, KeyGestureScope value) => target.SetValue(ScopeProperty, value);

    private static void Rewire(Control control)
    {
        BehaviorSupport.Replace(control, typeof(KeyGesture), () =>
        {
            if (Parse(control) is not { } gesture || GetCommand(control) is not { } command)
            {
                return null;
            }

            void keyDown(object? sender, KeyEventArgs args)
            {
                _ = sender;

                if (args.Handled || args.Key != gesture.Key || (args.KeyModifiers & gesture.Modifiers) != gesture.Modifiers)
                {
                    return;
                }

                if (command.CanExecute(null))
                {
                    command.Execute(null);
                    args.Handled = true;
                }
            }

            if (GetScope(control) == KeyGestureScope.Window)
            {
                if (TopLevel.GetTopLevel(control) is not { } top)
                {
                    // The window is not created yet: rebuild the subscription once the control enters the tree.
                    void onAttached(object? sender, VisualTreeAttachmentEventArgs args)
                    {
                        _ = sender;
                        _ = args;

                        control.AttachedToVisualTree -= onAttached;
                        Rewire(control);
                    }

                    control.AttachedToVisualTree += onAttached;
                    return new ActionSubscription(() => control.AttachedToVisualTree -= onAttached);
                }

                top.KeyDown += keyDown;
                return new ActionSubscription(() => top.KeyDown -= keyDown);
            }

            control.KeyDown += keyDown;
            return new ActionSubscription(() => control.KeyDown -= keyDown);
        });
    }

    private static Gesture? Parse(Control control)
    {
        if (GetKey(control) is not { Length: > 0 } name)
        {
            return null;
        }

        if (!Enum.TryParse<Key>(name, ignoreCase: true, out var key) || !Enum.IsDefined(key))
        {
            throw new InvalidOperationException(
              $"'{name}' is not a key: KeyGesture.Key takes a name of Avalonia.Input.Key, for example 'F5' or 'Left'.");
        }

        return new Gesture(key, ParseModifiers(GetModifiers(control)));
    }

    private static KeyModifiers ParseModifiers(string? modifiers)
    {
        var result = KeyModifiers.None;

        if (string.IsNullOrWhiteSpace(modifiers))
        {
            return result;
        }

        foreach (var part in modifiers.Split(
          ['+', ',', ' '],
          StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            result |= part.ToUpperInvariant() switch
            {
                "CTRL" or "CONTROL" => KeyModifiers.Control,
                "SHIFT" => KeyModifiers.Shift,
                "ALT" => KeyModifiers.Alt,
                "WIN" or "META" => KeyModifiers.Meta,
                _ => throw new InvalidOperationException(
                  $"'{part}' is not a modifier: KeyGesture.Modifiers takes Ctrl, Shift, Alt or Win."),
            };
        }

        return result;
    }

    /// <summary>
    /// Parsed key and modifiers; kept apart from the platform gesture so an unknown key is simply ignored.
    /// </summary>
    private sealed record Gesture(Key Key, KeyModifiers Modifiers);
}
