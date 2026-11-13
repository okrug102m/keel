using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Keel.Tasks;

namespace Keel.Behaviors;

/// <summary>
/// Runs a command with the file paths of the clipboard when the user presses Ctrl+V (Cmd+V on macOS) while
/// the element or a child of it has focus: <c>keel:PasteFiles.Command="{Binding AddFilesCommand}"</c>. The
/// parameter is <c>string[]</c>; a paste without files is ignored, so a text box keeps its normal behaviour.
/// </summary>
/// <remarks>
/// The clipboard is read asynchronously, so the key is not marked handled: a control that also accepts text
/// pastes it as usual. Use this on an attachment area or a list, and make a plain container
/// <c>Focusable</c> if it has no focusable child. Headless tests cannot put files on the clipboard, so only
/// the empty case is covered there.
/// </remarks>
public static class PasteFiles
{
    /// <summary>Command executed with the file paths; the parameter is <c>string[]</c>.</summary>
    public static readonly AttachedProperty<ICommand?> CommandProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, ICommand?>("Command");

    static PasteFiles()
    {
        CommandProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
    }

    /// <summary>Reads the command.</summary>
    public static ICommand? GetCommand(AvaloniaObject target) => target.GetValue(CommandProperty);

    /// <summary>Sets the command.</summary>
    public static void SetCommand(AvaloniaObject target, ICommand? value) => target.SetValue(CommandProperty, value);

    private static void Rewire(Control control)
    {
        BehaviorSupport.Replace(control, typeof(PasteFiles), () =>
        {
            if (GetCommand(control) == null)
            {
                return null;
            }

            void keyDown(object? sender, KeyEventArgs args)
            {
                _ = sender;

                // Ctrl на Windows и Linux, Cmd (Meta) на macOS: сочетание вставки своё на каждой платформе.
                if (args.Key != Key.V
                  || (!args.KeyModifiers.HasFlag(KeyModifiers.Control) && !args.KeyModifiers.HasFlag(KeyModifiers.Meta)))
                {
                    return;
                }

                if (TopLevel.GetTopLevel(control)?.Clipboard is { } clipboard)
                {
                    PasteAsync(control, clipboard).FireAndForget();
                }
            }

            control.AddHandler(InputElement.KeyDownEvent, keyDown, RoutingStrategies.Tunnel);

            return new ActionSubscription(() => control.RemoveHandler(InputElement.KeyDownEvent, keyDown));
        });
    }

    private static async Task PasteAsync(Control control, IClipboard clipboard)
    {
        if (await clipboard.TryGetDataAsync().ConfigureAwait(true) is not { } data)
        {
            return;
        }

        if (await data.TryGetFilesAsync().ConfigureAwait(true) is not { } items)
        {
            return;
        }

        var paths = items
          .Select(item => item.TryGetLocalPath())
          .OfType<string>()
          .ToArray();

        if (paths.Length == 0)
        {
            return;
        }

        var command = GetCommand(control);

        if (command?.CanExecute(paths) == true)
        {
            command.Execute(paths);
        }
    }
}
