using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;

namespace Keel.Behaviors;

/// <summary>
/// Accepts dropped files and runs a command with their paths:
/// <c>keel:DropFilesCommand.Command="{Binding AddFiles}"</c>. The command receives
/// <c>IReadOnlyList&lt;string&gt;</c> unless its own parameter is set.
/// </summary>
public static class DropFilesCommand
{
    /// <summary>Command executed with the dropped paths.</summary>
    public static readonly AttachedProperty<ICommand?> CommandProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, ICommand?>("Command");

    /// <summary>Parameter passed to the command; the paths when not set.</summary>
    public static readonly AttachedProperty<object?> CommandParameterProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, object?>("CommandParameter");

    static DropFilesCommand()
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
        BehaviorSupport.Replace(control, typeof(DropFilesCommand), () =>
        {
            if (GetCommand(control) is null)
            {
                return null;
            }

            DragDrop.SetAllowDrop(control, true);

            void dragOver(object? sender, DragEventArgs args)
            {
                _ = sender;

                args.DragEffects = HasFiles(args) ? DragDropEffects.Copy : DragDropEffects.None;
            }

            void drop(object? sender, DragEventArgs args)
            {
                _ = sender;

                var paths = Paths(args);

                if (paths.Length == 0)
                {
                    return;
                }

                var parameter = GetCommandParameter(control) ?? paths;

                if (GetCommand(control)?.CanExecute(parameter) == true)
                {
                    GetCommand(control)!.Execute(parameter);
                    args.Handled = true;
                }
            }

            control.AddHandler(DragDrop.DragOverEvent, dragOver);
            control.AddHandler(DragDrop.DropEvent, drop);

            return new ActionSubscription(() =>
            {
                control.RemoveHandler(DragDrop.DragOverEvent, dragOver);
                control.RemoveHandler(DragDrop.DropEvent, drop);
                DragDrop.SetAllowDrop(control, false);
            });
        });
    }

    // Asked on every pointer move, so the paths themselves are read only on the drop.
    private static bool HasFiles(DragEventArgs args) => args.DataTransfer?.Contains(DataFormat.File) == true;

    private static string[] Paths(DragEventArgs args)
    {
        var files = args.DataTransfer?.TryGetFiles();

        return files is null
          ? []
          : files
            .Select(item => item.Path.LocalPath)
            .Where(path => !string.IsNullOrEmpty(path))
            .ToArray();
    }
}
