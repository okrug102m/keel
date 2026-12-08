using System.Collections.ObjectModel;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Keel.Avalonia.Tests;

/// <summary>
/// Covers behaviors and triggers on the real Avalonia property system: generic events, and several
/// behaviors on one control not releasing each other.
/// </summary>
public class BehaviorTests
{
    [Fact]
    public void ScrollToEnd_FollowsTheLastItemAfterLayout() => AvaloniaTestHost.Run(() =>
    {
        var items = new ObservableCollection<int>(Enumerable.Range(0, 60));
        var list = new ListBox { ItemsSource = items, Width = 120, Height = 80 };
        ScrollToEnd.SetEnabled(list, true);

        var window = AvaloniaTestHost.Show(list, width: 200, height: 100);

        try
        {
            items.Add(60);
            Dispatcher.UIThread.RunJobs();

            var viewer = list.GetVisualDescendants().OfType<ScrollViewer>().Single();

            Assert.True(viewer.Extent.Height > viewer.Viewport.Height);
            Assert.True(viewer.Offset.Y >= viewer.Extent.Height - viewer.Viewport.Height - 1);
        }
        finally
        {
            window.Close();
        }
    });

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
    public void PropertyTrigger_RejectsAMisspeltPropertyName() => AvaloniaTestHost.Run(() =>
    {
        var border = new Border();

        var error = Assert.Throws<InvalidOperationException>(() => PropertyTrigger.SetProperty(border, "IsHoverd"));

        Assert.Contains("IsHoverd", error.Message);
    });

    [Fact]
    public void KeyGesture_RejectsAMisspeltKeyOrModifier() => AvaloniaTestHost.Run(() =>
    {
        var key = new Border();
        Assert.Throws<InvalidOperationException>(() => KeyGesture.SetKey(key, "NotAKey"));

        var modifiers = new Border();
        KeyGesture.SetKey(modifiers, "F5");
        Assert.Throws<InvalidOperationException>(() => KeyGesture.SetModifiers(modifiers, "Ctrl+Hyper"));
    });

    [Fact]
    public void EventToCommand_PassesTheArgumentsOfAnEventThatIsNotRouted()
    {
        AvaloniaTestHost.Run(() =>
        {
            var control = new PlainEventArgsControl();
            var command = new CountingCommand();

            EventToCommand.SetEvent(control, nameof(PlainEventArgsControl.Raised));
            EventToCommand.SetCommand(control, command);

            var args = new PlainEventArgs(42);
            control.Raise(args);

            Assert.Equal(1, command.Executions);
            Assert.Same(args, command.LastParameter);
        });
    }

    [Fact]
    public void EventToCommand_RejectsAnEventWithoutTheSenderAndEventArgsShape() => AvaloniaTestHost.Run(() =>
    {
        var control = new ShapeLessControl();

        var error = Assert.Throws<InvalidOperationException>(() =>
        {
            EventToCommand.SetEvent(control, nameof(ShapeLessControl.Pinged));
            EventToCommand.SetCommand(control, new CountingCommand());
        });

        Assert.Contains(nameof(ShapeLessControl.Pinged), error.Message, StringComparison.Ordinal);
    });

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

    [Fact]
    public void EventTrigger_KeepsOneStyleWhileTheEventsRepeat()
    {
        AvaloniaTestHost.Run(() =>
        {
            var button = new Button();
            var style = new Style();

            EventTrigger.SetEvent(button, "Click");
            EventTrigger.SetStyle(button, style);

            for (var index = 0; index < 20; index++)
            {
                // A changing duration used to allocate a timer per event; the style must stay single.
                EventTrigger.SetDuration(button, 5 + index % 3);
                button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

                Assert.Single(button.Styles, candidate => ReferenceEquals(candidate, style));
            }
        });
    }

    private sealed class CountingCommand : ICommand
    {
        public int Executions { get; private set; }

        public object? LastParameter { get; private set; }

        public event EventHandler? CanExecuteChanged
        {
            add { }
            remove { }
        }

        public bool CanExecute(object? parameter) => true;

        public void Execute(object? parameter)
        {
            Executions++;
            LastParameter = parameter;
        }
    }

    private sealed class PlainEventArgsControl : Control
    {
        public event EventHandler<PlainEventArgs>? Raised;

        public void Raise(PlainEventArgs args) => Raised?.Invoke(this, args);
    }

    private sealed class PlainEventArgs(int value) : EventArgs
    {
        public int Value { get; } = value;
    }

    private sealed class ShapeLessControl : Control
    {
        public event EventHandler<string>? Pinged;

        public void Raise() => Pinged?.Invoke(this, "ping");
    }
}
