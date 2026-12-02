using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

/// <summary>
/// The order of the overlay layers is one rule: a layer marked <see cref="OverlayOptions.TopMost"/> stays above
/// the ones opened after it, and the system back button, Escape and the drawing all pick the layer from it.
/// </summary>
public class OverlayLayerOrderTests
{
    [Fact]
    public void Back_ClosesTheTopMostLayerAndNotTheModalOpenedLater() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        using var provider = CreateProvider();
        var overlays = CreateService(provider);
        overlays.Attach(host);

        var pinnedTask = overlays.ShowAsync<object, object>(new object(), Pinned);
        var modalTask = overlays.ShowAsync<object, object>(new object(), new OverlayOptions { Modal = true });

        overlays.CloseTop();
        Pump();

        // The pinned layer is drawn above the modal, so the back button must not close the layer under it.
        Assert.True(pinnedTask.IsCompleted);
        Assert.False(modalTask.IsCompleted);
    });

    [Fact]
    public void TwoHosts_BackAndEscape_CloseTheSameTopLayer() => AvaloniaTestHost.Run(() =>
    {
        var escaped = Scenario((host, overlays) => Escape(host));
        var backed = Scenario((host, overlays) => overlays.CloseTop());

        Assert.True(escaped.PinnedClosed);
        Assert.False(escaped.ModalClosed);
        Assert.True(backed.PinnedClosed);
        Assert.False(backed.ModalClosed);
    });

    [Fact]
    public void Update_ThatMakesALayerTopMost_RaisesItForEscapeAndDrawing() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        using var provider = CreateProvider();
        var overlays = CreateService(provider);
        overlays.Attach(host);

        var picture = new object();
        var dialog = new object();
        var pictureTask = overlays.ShowAsync<object, object>(picture, new OverlayOptions { Modal = false });
        var dialogTask = overlays.ShowAsync<object, object>(dialog, new OverlayOptions { Modal = true });

        Assert.True(overlays.Update(picture, new OverlayOptions { Modal = false, TopMost = true }));

        var pictureView = host.Children.Single(child => ReferenceEquals(child.DataContext, picture));
        var dialogView = host.Children.Single(child => ReferenceEquals(child.DataContext, dialog));
        Assert.True(host.Children.IndexOf(pictureView) > host.Children.IndexOf(dialogView));

        Escape(host);
        Pump();

        Assert.True(pictureTask.IsCompleted);
        Assert.False(dialogTask.IsCompleted);
    });

    private static OverlayOptions Pinned => new() { Modal = false, TopMost = true };

    /// <summary>
    /// Opens the pinned layer in the first host and the modal in the second one, which is opened later, then
    /// dismisses one layer with <paramref name="dismiss"/> and reports which layers were closed.
    /// </summary>
    private static (bool PinnedClosed, bool ModalClosed) Scenario(Action<OverlayHost, OverlayService> dismiss)
    {
        var pinnedHost = new OverlayHost();
        var modalHost = new OverlayHost();
        using var provider = CreateProvider();
        var overlays = CreateService(provider);

        overlays.Attach(pinnedHost);
        var pinnedTask = overlays.ShowAsync<object, object>(new object(), Pinned);

        overlays.Attach(modalHost);
        var modalTask = overlays.ShowAsync<object, object>(new object(), new OverlayOptions { Modal = true });

        Assert.NotEmpty(pinnedHost.Children);
        Assert.NotEmpty(modalHost.Children);

        dismiss(pinnedHost, overlays);
        Pump();

        return (pinnedTask.IsCompleted, modalTask.IsCompleted);
    }

    private static void Escape(OverlayHost host)
    {
        host.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape });
    }

    private static void Pump()
    {
        // The completion of ShowAsync waits for the dispatcher: without pumping the tasks the continuations have not run.
        Dispatcher.UIThread.RunJobs();
    }

    private static ServiceProvider CreateProvider()
    {
        return new ServiceCollection()
          .AddSingleton<IViewFactory, BorderViewFactory>()
          .BuildServiceProvider();
    }

    private static OverlayService CreateService(ServiceProvider provider)
    {
        return new OverlayService(provider.GetRequiredService<IServiceScopeFactory>(), provider.GetRequiredService<IViewFactory>(), new UiDispatcher());
    }

    /// <summary>
    /// Every view model gets a plain border that carries it as a data context, so a test can tell the layers apart.
    /// </summary>
    private sealed class BorderViewFactory : IViewFactory
    {
        public Type? ResolveViewType(Type viewModelType) => null;

        public object Create(object viewModel)
        {
            return new Border { DataContext = viewModel, Background = Brushes.Transparent };
        }
    }
}
