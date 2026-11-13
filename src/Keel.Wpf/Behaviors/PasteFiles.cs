using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Keel.Behaviors;

/// <summary>
/// Runs a command with the file paths of the clipboard when the user presses Ctrl+V while the element or a
/// child of it has focus: <c>keel:PasteFiles.Command="{Binding AddFilesCommand}"</c>. The parameter is
/// <c>string[]</c>; a paste without files is ignored, so a text box keeps its normal behaviour.
/// </summary>
/// <remarks>
/// Use this on an attachment area or a list, and make a plain container <c>Focusable</c> if it has no
/// focusable child. When the clipboard carries files the key is marked handled, otherwise it is left for the
/// control.
/// </remarks>
public static class PasteFiles
{
    /// <summary>Command executed with the file paths; the parameter is <c>string[]</c>.</summary>
    public static readonly DependencyProperty CommandProperty =
      DependencyProperty.RegisterAttached("Command", typeof(ICommand), typeof(PasteFiles), new PropertyMetadata(null, OnChanged));

    /// <summary>Reads the command.</summary>
    public static ICommand? GetCommand(DependencyObject target) => (ICommand?)target.GetValue(CommandProperty);

    /// <summary>Sets the command.</summary>
    public static void SetCommand(DependencyObject target, ICommand? value) => target.SetValue(CommandProperty, value);

    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not Control control)
        {
            return;
        }

        BehaviorSupport.Replace(control, typeof(PasteFiles), () =>
        {
            if (GetCommand(control) == null)
            {
                return null;
            }

            void keyDown(object sender, KeyEventArgs args)
            {
                _ = sender;

                if (args.Key != Key.V
                  || !Keyboard.Modifiers.HasFlag(ModifierKeys.Control)
                  || !Clipboard.ContainsFileDropList())
                {
                    return;
                }

                var paths = Clipboard.GetFileDropList().Cast<string>().ToArray();
                var command = GetCommand(control);

                if (paths.Length == 0 || command?.CanExecute(paths) != true)
                {
                    return;
                }

                command.Execute(paths);
                args.Handled = true;
            }

            control.PreviewKeyDown += keyDown;

            return new ActionSubscription(() => control.PreviewKeyDown -= keyDown);
        });
    }
}
