using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Keel.Behaviors;
using Keel.Models;
using Keel.Views;

namespace Keel.Avalonia.Tests;

public class ViewLayerTests
{
    [Fact]
    public void VisibleWhen_TogglesTheControl() => AvaloniaTestHost.Run(() =>
    {
        var control = new Border();

        VisibleWhen.SetValue(control, false);
        Assert.False(control.IsVisible);

        VisibleWhen.SetValue(control, true);
        Assert.True(control.IsVisible);
    });

    [Fact]
    public void CollapsedWhen_WorksTheOtherWayRound() => AvaloniaTestHost.Run(() =>
    {
        var control = new Border();

        CollapsedWhen.SetValue(control, true);
        Assert.False(control.IsVisible);

        CollapsedWhen.SetValue(control, false);
        Assert.True(control.IsVisible);
    });

    [Fact]
    public void EmptyState_FollowsItsTitleUntilActivated() => AvaloniaTestHost.Run(() =>
    {
        var state = new EmptyState();

        state.Title = "Nothing yet";
        Assert.True(state.IsActive);
        Assert.True(state.IsVisible);

        state.Title = null;
        Assert.False(state.IsActive);
        Assert.False(state.IsVisible);

        state.IsActive = true;
        Assert.True(state.IsVisible);
    });

    [Fact]
    public void BusyHost_ShowsTheErrorPanel() => AvaloniaTestHost.Run(() =>
    {
        var busy = new BusyState();
        var content = new Border();
        var host = new BusyHost { State = busy, Content = content };
        var window = AvaloniaTestHost.Show(host);

        try
        {
            _ = busy.RunAsync(() => throw new InvalidOperationException("boom"));

            Assert.True(content.IsVisible);
            Assert.True(host.GetVisualDescendants().OfType<StackPanel>().Single().IsVisible);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void BusyHost_HidesTheContentWhileBusy() => AvaloniaTestHost.Run(() =>
    {
        var busy = new BusyState();
        var content = new Border();
        var host = new BusyHost { State = busy, HideContentWhileBusy = true, Content = content };
        var window = AvaloniaTestHost.Show(host);
        var gate = new TaskCompletionSource();

        try
        {
            _ = busy.RunAsync(() => gate.Task);

            Assert.False(content.IsEffectivelyVisible);
        }
        finally
        {
            gate.SetResult();
            window.Close();
        }
    });

    [Fact]
    public void BusyHost_KeepsTheVisibilityTheScreenSets() => AvaloniaTestHost.Run(() =>
    {
        var busy = new BusyState();
        var details = new Border { IsVisible = false };
        var host = new BusyHost { Content = details };
        var window = AvaloniaTestHost.Show(host);

        try
        {
            host.State = busy;

            // The layer of the screen is what gets hidden, never the parts inside it.
            Assert.False(details.IsVisible);

            host.HideContentWhileBusy = true;

            Assert.False(details.IsVisible);

            details.IsVisible = true;
            host.HideContentWhileBusy = false;

            Assert.True(details.IsVisible);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void BusyHost_StopsFollowingTheStateOutOfTheTree() => AvaloniaTestHost.Run(() =>
    {
        var gate = new TaskCompletionSource();
        var busy = new BusyState();
        var host = new BusyHost { State = busy };
        var panel = new Panel { Children = { host } };
        var window = AvaloniaTestHost.Show(panel);

        try
        {
            var busyLayer = ((Panel)host.Child!).Children.OfType<ContentControl>().First();

            _ = busy.RunAsync(() => gate.Task);
            AvaloniaTestHost.Relay();
            Assert.True(busyLayer.IsVisible);

            // The state outlives the control often enough, so a detached one must not keep its handler.
            panel.Children.Remove(host);
            gate.SetResult();
            AvaloniaTestHost.Relay();
            Assert.True(busyLayer.IsVisible);

            panel.Children.Add(host);
            AvaloniaTestHost.Relay();
            Assert.False(busyLayer.IsVisible);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void BusyHost_KeepsTheContentInstanceWhileShowingLayers() => AvaloniaTestHost.Run(() =>
    {
        var busy = new BusyState();
        var content = new Border();
        var host = new BusyHost { Content = content };
        var detached = 0;
        content.DetachedFromVisualTree += (_, _) => detached++;
        var window = AvaloniaTestHost.Show(host);

        try
        {
            host.State = busy;
            _ = busy.RunAsync(() => throw new InvalidOperationException("boom"));
            AvaloniaTestHost.Relay();

            Assert.Same(content, host.Content);
            Assert.Equal(0, detached);
            Assert.True(content.IsAttachedToVisualTree());
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void OverlayHost_AddsAndRemovesTheOverlay() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        var content = new Border();

        host.Show(content, closeOnEscape: true, closeOnOutsideClick: false, close: () => { });
        Assert.Contains(content, host.Children);

        host.Hide(content);
        Assert.DoesNotContain(content, host.Children);
    });

    [Fact]
    public void OverlayHost_EscapeClosesTheTopOverlay() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        var closed = false;

        host.Show(new Border(), closeOnEscape: true, closeOnOutsideClick: false, close: () => closed = true);

        host.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape });

        Assert.True(closed);
    });

    [Fact]
    public void OverlayHost_EscapeIsIgnoredWhenClosingIsOff() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        var closed = false;

        host.Show(new Border(), closeOnEscape: false, closeOnOutsideClick: false, close: () => closed = true);

        host.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape });

        Assert.False(closed);
    });
}
