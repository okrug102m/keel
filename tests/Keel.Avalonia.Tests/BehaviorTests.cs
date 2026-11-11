using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Keel.Behaviors;
using Keel.Triggers;

namespace Keel.Avalonia.Tests;

/// <summary>
/// Covers behaviors and triggers on the real Avalonia property system: generic events, and several
/// behaviors on one control not releasing each other.
/// </summary>
public class BehaviorTests
{
    [Fact]
    public void EventToCommand_HandlesAGenericEvent_AndSurvivesPropertyTrigger()
    {
        AvaloniaTestHost.Run(() =>
        {
            var button = new Button();
            var command = new CountingCommand();

            EventToCommand.SetEvent(button, "Click");
            EventToCommand.SetCommand(button, command);

            PropertyTrigger.SetProperty(button, "IsPointerOver");
            PropertyTrigger.SetEqual(button, true);
            PropertyTrigger.SetStyle(button, new Style());

            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Assert.Equal(1, command.Executions);
        });
    }

    [Fact]
    public void EventTrigger_HandlesAGenericEvent()
    {
        AvaloniaTestHost.Run(() =>
        {
            var button = new Button();
            var style = new Style();

            EventTrigger.SetEvent(button, "Click");
            EventTrigger.SetStyle(button, style);

            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Assert.Contains(style, button.Styles);
        });
    }

    private sealed class CountingCommand : ICommand
    {
        public int Executions { get; private set; }

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter) => Executions++;
    }
}
