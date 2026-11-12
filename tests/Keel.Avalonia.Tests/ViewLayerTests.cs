using Avalonia.Controls;
using Avalonia.Input;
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
        var host = new BusyHost { State = busy };
        host.Children.Add(content);

        _ = busy.RunAsync(() => throw new InvalidOperationException("boom"));

        Assert.True(content.IsVisible);
        Assert.True(host.Children.OfType<StackPanel>().Single().IsVisible);
    });

    [Fact]
    public void BusyHost_HidesTheContentWhileBusy() => AvaloniaTestHost.Run(() =>
    {
        var busy = new BusyState();
        var content = new Border();
        var host = new BusyHost { State = busy, HideContentWhileBusy = true };
        host.Children.Add(content);
        var gate = new TaskCompletionSource();

        _ = busy.RunAsync(() => gate.Task);

        Assert.False(content.IsVisible);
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
