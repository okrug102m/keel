using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Keel.Behaviors;

namespace Keel.Avalonia.Tests;

/// <summary>
/// Behaviors that need a real control tree: they are checked through a shown window and synthetic input,
/// because a template, a viewport and hit testing exist only there.
/// </summary>
public class InputBehaviorTests
{
    private static Border Surface(double width = 100, double height = 40)
    {
        return new Border
        {
            Width = width,
            Height = height,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Background = new SolidColorBrush(Colors.Transparent),
        };
    }

    [Fact]
    public void HoldCommand_RunsBothCommands() => AvaloniaTestHost.Run(() =>
    {
        var pressed = 0;
        var released = 0;
        var control = Surface();
        HoldCommand.SetCommand(control, new Keel.Commands.RelayCommand(() => pressed++));
        HoldCommand.SetReleaseCommand(control, new Keel.Commands.RelayCommand(() => released++));

        var window = AvaloniaTestHost.Show(control, width: 200, height: 100);

        try
        {
            window.MouseDown(new Point(20, 20), MouseButton.Left);
            window.MouseUp(new Point(20, 20), MouseButton.Left);

            Assert.Equal(1, pressed);
            Assert.Equal(1, released);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void HoldCommand_WithoutAReleaseCommand_StillRunsThePress() => AvaloniaTestHost.Run(() =>
    {
        var pressed = 0;
        var control = Surface();
        HoldCommand.SetCommand(control, new Keel.Commands.RelayCommand(() => pressed++));

        var window = AvaloniaTestHost.Show(control, width: 200, height: 100);

        try
        {
            window.MouseDown(new Point(20, 20), MouseButton.Left);
            window.MouseUp(new Point(20, 20), MouseButton.Left);

            Assert.Equal(1, pressed);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void HoldCommand_IgnoresTheSecondaryButton() => AvaloniaTestHost.Run(() =>
    {
        var pressed = 0;
        var released = 0;
        var control = Surface();
        HoldCommand.SetCommand(control, new Keel.Commands.RelayCommand(() => pressed++));
        HoldCommand.SetReleaseCommand(control, new Keel.Commands.RelayCommand(() => released++));

        var window = AvaloniaTestHost.Show(control, width: 200, height: 100);

        try
        {
            window.MouseDown(new Point(20, 20), MouseButton.Right);
            window.MouseUp(new Point(20, 20), MouseButton.Right);

            Assert.Equal(0, pressed);
            Assert.Equal(0, released);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void HoldCommand_EndsTheWorkWhenThePointerLeavesTheControl() => AvaloniaTestHost.Run(() =>
    {
        var pressed = 0;
        var released = 0;
        var control = Surface();
        HoldCommand.SetCommand(control, new Keel.Commands.RelayCommand(() => pressed++));
        HoldCommand.SetReleaseCommand(control, new Keel.Commands.RelayCommand(() => released++));

        var window = AvaloniaTestHost.Show(control, width: 200, height: 100);

        try
        {
            window.MouseDown(new Point(20, 20), MouseButton.Left);
            Assert.Equal(1, pressed);

            // The pointer left the control before the release: the control holds it, so the work still stops.
            window.MouseMove(new Point(180, 90));
            window.MouseUp(new Point(180, 90), MouseButton.Left);

            Assert.Equal(1, released);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void DismissOnClick_RunsOnlyForAPressOutside() => AvaloniaTestHost.Run(() =>
    {
        var dismissed = 0;
        var popup = Surface();
        DismissOnClick.SetCommand(popup, new Keel.Commands.RelayCommand(() => dismissed++));

        var root = new Grid();
        root.Children.Add(popup);

        var window = AvaloniaTestHost.Show(root, width: 200, height: 100);

        try
        {
            window.MouseDown(new Point(150, 80), MouseButton.Left);
            window.MouseUp(new Point(150, 80), MouseButton.Left);

            Assert.Equal(1, dismissed);

            window.MouseDown(new Point(20, 20), MouseButton.Left);
            window.MouseUp(new Point(20, 20), MouseButton.Left);

            Assert.Equal(1, dismissed);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void PasteFiles_WithoutFilesOnTheClipboard_LeavesTheKeyAlone() => AvaloniaTestHost.Run(() =>
    {
        var pasted = 0;
        var control = Surface();
        PasteFiles.SetCommand(control, new Keel.Commands.RelayCommand<string[]>(_ => pasted++));

        var window = AvaloniaTestHost.Show(control, width: 200, height: 100);

        try
        {
            window.KeyPressQwerty(PhysicalKey.V, RawInputModifiers.Control);
            AvaloniaTestHost.Relay();

            // A headless clipboard cannot hold files: the command has to stay silent instead of failing.
            Assert.Equal(0, pasted);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void HoldCommand_SurvivesLeavingAndReturningToTheTree() => AvaloniaTestHost.Run(() =>
    {
        var pressed = 0;
        var control = Surface();
        HoldCommand.SetCommand(control, new Keel.Commands.RelayCommand(() => pressed++));

        var root = new Grid();
        root.Children.Add(control);

        var window = AvaloniaTestHost.Show(root, width: 200, height: 100);

        try
        {
            window.MouseDown(new Point(20, 20), MouseButton.Left);
            window.MouseUp(new Point(20, 20), MouseButton.Left);
            Assert.Equal(1, pressed);

            // The tab switched: the element left the tree and came back without a property change.
            root.Children.Remove(control);
            AvaloniaTestHost.Relay();
            root.Children.Add(control);
            AvaloniaTestHost.Relay();

            window.MouseDown(new Point(20, 20), MouseButton.Left);
            window.MouseUp(new Point(20, 20), MouseButton.Left);
            Assert.Equal(2, pressed);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void HorizontalScroll_MovesTheViewportAndStopsAtTheEnd() => AvaloniaTestHost.Run(() =>
    {
        var viewer = new ScrollViewer
        {
            Content = new Border { Width = 1000, Height = 40, Background = new SolidColorBrush(Colors.Gray) },
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
        };
        var next = new Button { Content = ">" };
        HorizontalScroll.SetTarget(next, viewer);
        HorizontalScroll.SetDirection(next, HorizontalScrollDirection.Right);

        var root = new StackPanel { Children = { viewer, next } };
        var window = AvaloniaTestHost.Show(root, width: 200, height: 120);

        try
        {
            Assert.True(viewer.Extent.Width > viewer.Viewport.Width, "the strip has to be scrollable");

            next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.True(viewer.Offset.X > 0);

            HorizontalScroll.SetDirection(next, HorizontalScrollDirection.Left);
            next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal(0, viewer.Offset.X);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void FocusTrigger_MovesTheFocusOnEachIncrement() => AvaloniaTestHost.Run(() =>
    {
        var first = new TextBox();
        var second = new TextBox();
        FocusTrigger.SetValue(second, 0);

        var root = new StackPanel { Children = { first, second } };
        var window = AvaloniaTestHost.Show(root, width: 200, height: 120);

        try
        {
            Assert.True(first.Focus());

            // Zero is the initial value of the binding: the focus is not taken.
            FocusTrigger.SetValue(second, 0);
            Assert.True(first.IsFocused);

            FocusTrigger.SetValue(second, 1);
            Assert.True(second.IsFocused);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void ScrollToItem_CentresTheItemInTheViewport() => AvaloniaTestHost.Run(() =>
    {
        var items = Enumerable.Range(0, 200).Select(index => $"item {index}").ToList();
        var list = new ItemsControl
        {
            ItemsSource = items,
            ItemTemplate = new FuncDataTemplate<string>((value, _) => new TextBlock { Text = value, Height = 24 }),
        };
        var viewer = new ScrollViewer { Content = list };
        var window = AvaloniaTestHost.Show(viewer, width: 200, height: 100);

        try
        {
            Assert.True(viewer.Extent.Height > viewer.Viewport.Height, "the list has to be scrollable");

            ScrollToItem.SetValue(viewer, items[^1]);
            AvaloniaTestHost.Relay();

            Assert.True(viewer.Offset.Y > 0);
            Assert.True(viewer.Offset.Y <= viewer.Extent.Height - viewer.Viewport.Height);
        }
        finally
        {
            window.Close();
        }
    });
}
