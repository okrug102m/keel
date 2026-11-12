using System.Windows;
using System.Windows.Input;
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
    public static readonly DependencyProperty KeyProperty = DependencyProperty.RegisterAttached(
      "Key",
      typeof(string),
      typeof(KeyGesture),
      new PropertyMetadata(null, OnChanged));

    /// <summary>Modifiers separated by <c>+</c>, for example <c>Ctrl+Shift</c>.</summary>
    public static readonly DependencyProperty ModifiersProperty = DependencyProperty.RegisterAttached(
      "Modifiers",
      typeof(string),
      typeof(KeyGesture),
      new PropertyMetadata(null, OnChanged));

    /// <summary>Command executed when the key and the modifiers match.</summary>
    public static readonly DependencyProperty CommandProperty = DependencyProperty.RegisterAttached(
      "Command",
      typeof(ICommand),
      typeof(KeyGesture),
      new PropertyMetadata(null, OnChanged));

    /// <summary>Where the shortcut is listened to.</summary>
    public static readonly DependencyProperty ScopeProperty = DependencyProperty.RegisterAttached(
      "Scope",
      typeof(KeyGestureScope),
      typeof(KeyGesture),
      new PropertyMetadata(KeyGestureScope.Element, OnChanged));

    /// <summary>Reads the key name.</summary>
    public static string? GetKey(DependencyObject target) => (string?)target.GetValue(KeyProperty);

    /// <summary>Sets the key name.</summary>
    public static void SetKey(DependencyObject target, string? value) => target.SetValue(KeyProperty, value);

    /// <summary>Reads the modifiers.</summary>
    public static string? GetModifiers(DependencyObject target) => (string?)target.GetValue(ModifiersProperty);

    /// <summary>Sets the modifiers.</summary>
    public static void SetModifiers(DependencyObject target, string? value) => target.SetValue(ModifiersProperty, value);

    /// <summary>Reads the command.</summary>
    public static ICommand? GetCommand(DependencyObject target) => (ICommand?)target.GetValue(CommandProperty);

    /// <summary>Sets the command.</summary>
    public static void SetCommand(DependencyObject target, ICommand? value) => target.SetValue(CommandProperty, value);

    /// <summary>Reads the scope.</summary>
    public static KeyGestureScope GetScope(DependencyObject target) => (KeyGestureScope)target.GetValue(ScopeProperty);

    /// <summary>Sets the scope.</summary>
    public static void SetScope(DependencyObject target, KeyGestureScope value) => target.SetValue(ScopeProperty, value);

    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is FrameworkElement element)
        {
            Rewire(element);
        }
    }

    private static void Rewire(FrameworkElement element)
    {
        BehaviorSupport.Replace(element, typeof(KeyGesture), () =>
        {
            if (Parse(element) is not { } gesture || GetCommand(element) is not { } command)
            {
                return null;
            }

            void keyDown(object sender, KeyEventArgs args)
            {
                _ = sender;

                if (args.Handled
                  || args.Key != gesture.Key
                  || (Keyboard.Modifiers & gesture.Modifiers) != gesture.Modifiers)
                {
                    return;
                }

                if (command.CanExecute(null))
                {
                    command.Execute(null);
                    args.Handled = true;
                }
            }

            if (GetScope(element) == KeyGestureScope.Window)
            {
                if (Window.GetWindow(element) is not { } window)
                {
                    // Окно ещё не создано: пересоберём подписку, когда элемент появится в дереве.
                    void onLoaded(object sender, RoutedEventArgs args)
                    {
                        _ = sender;
                        _ = args;

                        element.Loaded -= onLoaded;
                        Rewire(element);
                    }

                    element.Loaded += onLoaded;
                    return new ActionSubscription(() => element.Loaded -= onLoaded);
                }

                window.KeyDown += keyDown;
                return new ActionSubscription(() => window.KeyDown -= keyDown);
            }

            element.KeyDown += keyDown;
            return new ActionSubscription(() => element.KeyDown -= keyDown);
        });
    }

    private static Gesture? Parse(DependencyObject target)
    {
        if (GetKey(target) is not { Length: > 0 } name || !Enum.TryParse<Key>(name, ignoreCase: true, out var key))
        {
            return null;
        }

        return new Gesture(key, ParseModifiers(GetModifiers(target)));
    }

    private static ModifierKeys ParseModifiers(string? modifiers)
    {
        var result = ModifierKeys.None;

        if (string.IsNullOrWhiteSpace(modifiers))
        {
            return result;
        }

        foreach (var part in modifiers.Split(['+', ',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            result |= part.ToUpperInvariant() switch
            {
                "CTRL" or "CONTROL" => ModifierKeys.Control,
                "SHIFT" => ModifierKeys.Shift,
                "ALT" => ModifierKeys.Alt,
                "WIN" or "META" => ModifierKeys.Windows,
                _ => ModifierKeys.None,
            };
        }

        return result;
    }

    /// <summary>
    /// Parsed key and modifiers; kept apart from the platform types so an unknown key is simply ignored.
    /// </summary>
    private sealed record Gesture(Key Key, ModifierKeys Modifiers);
}
