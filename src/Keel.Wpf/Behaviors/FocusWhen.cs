using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Keel.Behaviors;

/// <summary>
/// Moves the focus to a control when the condition becomes true:
/// <c>keel:FocusWhen.Value="{Binding IsEditing}"</c>, with <c>keel:FocusWhen.SelectAll="True"</c> to select the
/// text of a field.
/// </summary>
public static class FocusWhen
{
    /// <summary>Condition that focuses the control.</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached(
      "Value",
      typeof(bool),
      typeof(FocusWhen),
      new PropertyMetadata(false, OnValueChanged));

    /// <summary>Selects the text of the control when it is a text field.</summary>
    public static readonly DependencyProperty SelectAllProperty = DependencyProperty.RegisterAttached(
      "SelectAll",
      typeof(bool),
      typeof(FocusWhen),
      new PropertyMetadata(false));

    /// <summary>Reads the condition.</summary>
    public static bool GetValue(DependencyObject target) => (bool)target.GetValue(ValueProperty);

    /// <summary>Sets the condition.</summary>
    public static void SetValue(DependencyObject target, bool value) => target.SetValue(ValueProperty, value);

    /// <summary>Reads the select-all flag.</summary>
    public static bool GetSelectAll(DependencyObject target) => (bool)target.GetValue(SelectAllProperty);

    /// <summary>Sets the select-all flag.</summary>
    public static void SetSelectAll(DependencyObject target, bool value) => target.SetValue(SelectAllProperty, value);

    private static void OnValueChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not Control control || args.NewValue is not true)
        {
            return;
        }

        MoveFocus(control);
    }

    private static void MoveFocus(Control control)
    {
        if (!control.IsLoaded)
        {
            void onLoaded(object sender, RoutedEventArgs args)
            {
                _ = sender;
                _ = args;

                control.Loaded -= onLoaded;
                MoveFocus(control);
            }

            control.Loaded += onLoaded;
            return;
        }

        _ = control.Focus();

        if (GetSelectAll(control) && control is TextBoxBase text)
        {
            text.SelectAll();
        }
    }
}
