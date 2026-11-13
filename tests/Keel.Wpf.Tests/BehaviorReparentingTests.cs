using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Keel.Behaviors;

namespace Keel.Wpf.Tests;

/// <summary>
/// A behavior has to keep working when its element leaves the tree and comes back, which is what tabs,
/// templates and virtualized panels do all the time.
/// </summary>
public class BehaviorReparentingTests
{
    [Fact]
    public void EventToCommand_SurvivesLeavingAndReturningToTheTree() => UiThread.Run(() =>
    {
        var clicked = 0;
        var button = new Button();
        EventToCommand.SetEvent(button, nameof(Button.Click));
        EventToCommand.SetCommand(button, new Keel.Commands.RelayCommand(() => clicked++));

        var root = new Grid();
        root.Children.Add(button);

        var window = new Window { Content = root, Width = 200, Height = 100 };
        window.Show();

        try
        {
            Raise(button);
            Assert.Equal(1, clicked);

            // Вкладка переключилась: элемент выгрузился и загрузился снова без изменения свойств.
            root.Children.Remove(button);
            Pump();

            root.Children.Add(button);
            Pump();

            Raise(button);
            Assert.Equal(2, clicked);
        }
        finally
        {
            window.Close();
        }
    });

    private static void Raise(Button button)
    {
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    /// <summary>
    /// Gives the dispatcher a pass so the pending loaded and unloaded work runs before the next assertion.
    /// </summary>
    private static void Pump()
    {
        Dispatcher.CurrentDispatcher.Invoke(static () => { }, DispatcherPriority.ContextIdle);
    }
}
