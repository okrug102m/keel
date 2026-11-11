using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace Keel.Behaviors;

/// <summary>
/// Selects the whole text as soon as a text box gets focus:
/// <c>&lt;TextBox keel:SelectAllOnFocus.Enabled="True" /&gt;</c>.
/// </summary>
public static class SelectAllOnFocus
{
    /// <summary>Turns the selection on focus on.</summary>
    public static readonly AttachedProperty<bool> EnabledProperty =
      AvaloniaProperty.RegisterAttached<Control, TextBox, bool>("Enabled");

    static SelectAllOnFocus()
    {
        EnabledProperty.Changed.AddClassHandler<TextBox>(OnEnabledChanged);
    }

    /// <summary>Reads the flag.</summary>
    public static bool GetEnabled(AvaloniaObject target) => target.GetValue(EnabledProperty);

    /// <summary>Sets the flag.</summary>
    public static void SetEnabled(AvaloniaObject target, bool value) => target.SetValue(EnabledProperty, value);

    private static void OnEnabledChanged(TextBox textBox, AvaloniaPropertyChangedEventArgs args)
    {
        BehaviorSupport.Replace(textBox, typeof(SelectAllOnFocus), () =>
        {
            if (!args.GetNewValue<bool>())
            {
                return null;
            }

            void gotFocus(object? sender, FocusChangedEventArgs focusArgs)
            {
                _ = sender;
                _ = focusArgs;

                textBox.SelectAll();
            }

            textBox.GotFocus += gotFocus;
            return new ActionSubscription(() => textBox.GotFocus -= gotFocus);
        });
    }
}
