using System.Windows;
using System.Windows.Input;

namespace Keel.Behaviors;

/// <summary>
/// Accepts dropped files and runs a command with their paths:
/// <c>keel:DropFilesCommand.Command="{Binding AddFiles}"</c>. The command receives
/// <c>string[]</c> unless its own parameter is set.
/// </summary>
public static class DropFilesCommand
{
    /// <summary>Command executed with the dropped paths.</summary>
    public static readonly DependencyProperty CommandProperty =
      DependencyProperty.RegisterAttached("Command", typeof(ICommand), typeof(DropFilesCommand), new PropertyMetadata(null, OnChanged));

    /// <summary>Parameter passed to the command; the paths when not set.</summary>
    public static readonly DependencyProperty CommandParameterProperty =
      DependencyProperty.RegisterAttached("CommandParameter", typeof(object), typeof(DropFilesCommand), new PropertyMetadata(null));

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
        if (target is not UIElement element)
        {
            return;
        }

        if (args.NewValue is null)
        {
            if (element is FrameworkElement frameworkElement)
            {
                BehaviorSupport.Release(frameworkElement, typeof(DropFilesCommand));
            }

            return;
        }

        if (element is not FrameworkElement owner)
        {
            return;
        }

        BehaviorSupport.Replace(owner, typeof(DropFilesCommand), () =>
        {
            element.AllowDrop = true;

            void dragOver(object sender, DragEventArgs dragArgs)
            {
                _ = sender;

                dragArgs.Effects = dragArgs.Data.GetDataPresent(DataFormats.FileDrop)
                  ? DragDropEffects.Copy
                  : DragDropEffects.None;

                dragArgs.Handled = true;
            }

            void drop(object sender, DragEventArgs dragArgs)
            {
                _ = sender;

                if (dragArgs.Data.GetData(DataFormats.FileDrop) is not string[] paths || paths.Length == 0)
                {
                    return;
                }

                var parameter = GetCommandParameter(element) ?? paths;

                if (BehaviorSupport.TryExecute(GetCommand(element), parameter))
                {
                    dragArgs.Handled = true;
                }
            }

            element.DragOver += dragOver;
            element.Drop += drop;

            return new ActionSubscription(() =>
            {
                element.DragOver -= dragOver;
                element.Drop -= drop;
                element.AllowDrop = false;
            });
        });
    }
}
