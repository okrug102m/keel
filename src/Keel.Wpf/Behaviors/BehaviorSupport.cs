using System.Windows;
using System.Windows.Input;

namespace Keel.Behaviors;

/// <summary>
/// Bookkeeping shared by the WPF behaviors: the handler is removed when the element is unloaded, so a
/// recycled item container does not keep a live subscription.
/// </summary>
internal static class BehaviorSupport
{
    /// <summary>
    /// Runs <paramref name="detach"/> once, when <paramref name="element"/> is unloaded.
    /// </summary>
    public static void OnUnloaded(FrameworkElement element, Action detach)
    {
        void unloaded(object sender, RoutedEventArgs args)
        {
            _ = sender;
            _ = args;

            element.Unloaded -= unloaded;
            detach();
        }

        element.Unloaded += unloaded;
    }

    /// <summary>
    /// Executes <paramref name="command"/> when it can run with <paramref name="parameter"/>.
    /// </summary>
    public static bool TryExecute(ICommand? command, object? parameter)
    {
        if (command?.CanExecute(parameter) != true)
        {
            return false;
        }

        command.Execute(parameter);

        return true;
    }
}
