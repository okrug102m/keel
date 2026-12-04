using Avalonia.Controls;

namespace Keel.Avalonia.Tests;

public class AsyncContentTests
{
    [Fact]
    public void EmptyLayerIsHiddenWhileBusyAndAfterFailure() => AvaloniaTestHost.Run(() =>
    {
        var state = new BusyState();
        var content = new Border();
        var empty = new Border();
        var control = new AsyncContent
        {
            Content = content,
            EmptyContent = empty,
            IsEmpty = true,
        };
        var window = AvaloniaTestHost.Show(control);

        try
        {
            var layers = (Grid)control.Child!;
            var busy = (BusyHost)layers.Children[0];
            var emptyLayer = layers.Children.OfType<ContentControl>().Last();

            Assert.Same(content, busy.Content);
            Assert.True(emptyLayer.IsVisible);

            control.State = state;

            var gate = new TaskCompletionSource();
            _ = state.RunAsync(() => gate.Task);
            AvaloniaTestHost.Relay();

            Assert.False(emptyLayer.IsVisible);

            gate.SetResult();
            AvaloniaTestHost.Relay();

            Assert.True(emptyLayer.IsVisible);

            _ = state.RunAsync(() => throw new InvalidOperationException("boom"));
            AvaloniaTestHost.Relay();

            Assert.False(emptyLayer.IsVisible);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void WithoutEmptyFlagTheContentIsShown() => AvaloniaTestHost.Run(() =>
    {
        var content = new Border();
        var control = new AsyncContent { Content = content, IsEmpty = false };
        var window = AvaloniaTestHost.Show(control);

        try
        {
            var layers = (Grid)control.Child!;
            var emptyLayer = layers.Children.OfType<ContentControl>().Last();

            Assert.Same(content, control.Content);
            Assert.False(emptyLayer.IsVisible);
        }
        finally
        {
            window.Close();
        }
    });
}
