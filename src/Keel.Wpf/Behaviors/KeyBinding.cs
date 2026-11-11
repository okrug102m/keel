using System.Windows;
using System.Windows.Input;

namespace Keel.Behaviors;

/// <summary>
/// Keyboard shortcut: <c>keel:KeyBinding.Key="S" keel:KeyBinding.Modifiers="Ctrl"
/// keel:KeyBinding.Command="{Binding Save}"</c>.
/// </summary>
public static class KeyBinding
{
    /// <summary>Key of the shortcut.</summary>
    public static readonly DependencyProperty KeyProperty =
      DependencyProperty.RegisterAttached("Key", typeof(Key), typeof(KeyBinding), new PropertyMetadata(Key.None, OnChanged));

    /// <summary>Modifiers of the shortcut.</summary>
    public static readonly DependencyProperty ModifiersProperty =
      DependencyProperty.RegisterAttached("Modifiers", typeof(ModifierKeys), typeof(KeyBinding), new PropertyMetadata(ModifierKeys.None, OnChanged));

    /// <summary>Command executed when the shortcut is pressed.</summary>
    public static readonly DependencyProperty CommandProperty =
      DependencyProperty.RegisterAttached("Command", typeof(ICommand), typeof(KeyBinding), new PropertyMetadata(null, OnChanged));

    /// <summary>Parameter passed to the command; the key event arguments when not set.</summary>
    public static readonly DependencyProperty CommandParameterProperty =
      DependencyProperty.RegisterAttached("CommandParameter", typeof(object), typeof(KeyBinding), new PropertyMetadata(null));

    /// <summary>Reads the key.</summary>
    public static Key GetKey(DependencyObject target) => (Key)target.GetValue(KeyProperty);

    /// <summary>Sets the key.</summary>
    public static void SetKey(DependencyObject target, Key value) => target.SetValue(KeyProperty, value);

    /// <summary>Reads the modifiers.</summary>
    public static ModifierKeys GetModifiers(DependencyObject target) => (ModifierKeys)target.GetValue(ModifiersProperty);

    /// <summary>Sets the modifiers.</summary>
    public static void SetModifiers(DependencyObject target, ModifierKeys value) => target.SetValue(ModifiersProperty, value);

    /// <summary>Reads the command.</summary>
    public static ICommand? GetCommand(DependencyObject target) => (ICommand?)target.GetValue(CommandProperty);

    /// <summary>Sets the command.</summary>
    public static void SetCommand(DependencyObject target, ICommand? value) => target.SetValue(CommandProperty, value);

    /// <summary>Reads the parameter.</summary>
    public static object? GetCommandParameter(DependencyObject target) => target.GetValue(CommandParameterProperty);

    /// <summary>Sets the parameter.</summary>
    public static void SetCommandParameter(DependencyObject target, object? value) => target.SetValue(CommandParameterProperty, value);

    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not FrameworkElement element)
        {
            return;
        }

        if (args.OldValue is not null && args.NewValue is null)
        {
            return;
        }

        if (GetCommand(element) is null || GetKey(element) == Key.None)
        {
            return;
        }

        void keyDown(object sender, KeyEventArgs keyArgs)
        {
            _ = sender;

            if (keyArgs.Handled || keyArgs.Key != GetKey(element) || Keyboard.Modifiers != GetModifiers(element))
            {
                return;
            }

            var parameter = GetCommandParameter(element) ?? keyArgs;

            if (BehaviorSupport.TryExecute(GetCommand(element), parameter))
            {
                keyArgs.Handled = true;
            }
        }

        element.PreviewKeyDown -= keyDown;
        element.PreviewKeyDown += keyDown;
        BehaviorSupport.OnUnloaded(element, () => element.PreviewKeyDown -= keyDown);
    }
}
