using Avalonia;
using Avalonia.Controls;

namespace Keel.Behaviors;

/// <summary>
/// Moves the focus to a control when the condition becomes true:
/// <c>keel:FocusWhen.Value="{Binding IsEditing}"</c>, with <c>keel:FocusWhen.SelectAll="True"</c> to select the
/// text of a field.
/// </summary>
public static class FocusWhen
{
    /// <summary>Condition that focuses the control.</summary>
    public static readonly AttachedProperty<bool> ValueProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, bool>("Value");

    /// <summary>Selects the text of the control when it is a text field.</summary>
    public static readonly AttachedProperty<bool> SelectAllProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, bool>("SelectAll");

    static FocusWhen()
    {
        ValueProperty.Changed.AddClassHandler<Control>(OnValueChanged);
    }

    /// <summary>Reads the condition.</summary>
    public static bool GetValue(AvaloniaObject target) => target.GetValue(ValueProperty);

    /// <summary>Sets the condition.</summary>
    public static void SetValue(AvaloniaObject target, bool value) => target.SetValue(ValueProperty, value);

    /// <summary>Reads the select-all flag.</summary>
    public static bool GetSelectAll(AvaloniaObject target) => target.GetValue(SelectAllProperty);

    /// <summary>Sets the select-all flag.</summary>
    public static void SetSelectAll(AvaloniaObject target, bool value) => target.SetValue(SelectAllProperty, value);

    private static void OnValueChanged(Control control, AvaloniaPropertyChangedEventArgs args)
    {
        if (!args.GetNewValue<bool>())
        {
            return;
        }

        MoveFocus(control);
    }

    private static void MoveFocus(Control control)
    {
        if (TopLevel.GetTopLevel(control) is null)
        {
            void focusOnAttach(object? sender, VisualTreeAttachmentEventArgs attachment)
            {
                _ = sender;
                _ = attachment;

                control.AttachedToVisualTree -= focusOnAttach;
                MoveFocus(control);
            }

            control.AttachedToVisualTree += focusOnAttach;
            return;
        }

        _ = control.Focus();

        if (GetSelectAll(control) && control is TextBox text)
        {
            text.SelectAll();
        }
    }
}
