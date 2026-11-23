using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Keel.Abstractions;
using Keel.Models;
using Keel.Services;
using Keel.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

/// <summary>
/// The single root of an application: the screen, the overlays over it, the back request and the safe area, in
/// the same control for a window and for the single view of a mobile application.
/// </summary>
public class ApplicationRootTests
{
    [Fact]
    public void Content_FillsTheRoot() => AvaloniaTestHost.Run(() =>
    {
        var screen = new Border();
        var root = new ApplicationRoot { Content = screen };

        var window = AvaloniaTestHost.Show(root, 300, 200);

        Assert.True(screen.Bounds.Width > 0);
        Assert.True(screen.Bounds.Height > 0);

        window.Close();
    });

    [Fact]
    public void Overlay_IsDrawnInsideTheRoot() => AvaloniaTestHost.Run(() =>
    {
        var root = new ApplicationRoot();
        var window = AvaloniaTestHost.Show(root, 300, 200);
        var overlays = Application.Current is TestApp { AppContainer: { } services }
          ? services.GetRequiredService<IOverlayService>()
          : throw new InvalidOperationException("the test application has no container");

        _ = overlays.ShowAsync<object, object>(new object());
        AvaloniaTestHost.Relay();

        Assert.NotEmpty(root.Overlays.Children);

        window.Close();
    });

    [Fact]
    public void BackRequest_GoesThroughTheRouter() => AvaloniaTestHost.Run(() =>
    {
        var router = new CountingRouter();
        var root = new ApplicationRoot();
        var window = AvaloniaTestHost.Show(root);
        root.Back.Attach(router);

        Assert.True(root.Back.GoBack());
        Assert.Equal(1, router.Calls);

        window.Close();
    });

    [Fact]
    public void Backdrop_ReachesTheModalLayer() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost { Backdrop = Brushes.Black };
        var content = new Border { Width = 80, Height = 60 };

        host.Show(content, new OverlayOptions { Modal = true }, () => { });
        Arrange(host, 300, 200);

        var backdrop = host.Children.OfType<Border>().First(child => !ReferenceEquals(child, content));
        Assert.Same(Brushes.Black, backdrop.Background);

        host.Backdrop = Brushes.Gray;

        Assert.Same(Brushes.Gray, backdrop.Background);
    });

    [Fact]
    public void DetachedHost_HandsTheOverlaysBack() => AvaloniaTestHost.Run(() =>
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var service = new OverlayService(provider, new ViewFactory(provider), new UiDispatcher());
        var first = new OverlayHost();
        var second = new OverlayHost();

        first.Attach(service);
        second.Attach(service);

        _ = service.ShowAsync<object, object>(new object());
        Arrange(second, 200, 100);

        Assert.NotEmpty(second.Children);
        Assert.Empty(first.Children);

        second.Detach(service);

        _ = service.ShowAsync<object, object>(new object());
        Arrange(first, 200, 100);

        Assert.NotEmpty(first.Children);
    });

    [Fact]
    public void SafeArea_InsetsTheScreen() => AvaloniaTestHost.Run(() =>
    {
        var screen = new Border();
        var root = new PaddedRoot
        {
            Padding = new Thickness(0, 40, 0, 20),
            Content = screen,
        };

        var window = AvaloniaTestHost.Show(root, 300, 300);
        AvaloniaTestHost.Relay();

        var offset = screen.TranslatePoint(new Point(0, 0), root);

        Assert.Equal(40, offset?.Y);

        window.Close();
    });

    [Fact]
    public void WindowService_ReportsWhatTheLifetimeAllows() => AvaloniaTestHost.Run(() =>
    {
        var service = ((TestApp)Application.Current!).AppContainer!.GetRequiredService<IWindowService>();

        Assert.Equal(
          Application.Current!.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime,
          service.IsSupported);
    });

    private static void Arrange(Control control, double width, double height)
    {
        control.Measure(new Size(width, height));
        control.Arrange(new Rect(0, 0, width, height));
    }

    /// <summary>
    /// Root with insets of its own: the platform ones come from the top level and are zero headless.
    /// </summary>
    private sealed class PaddedRoot : ApplicationRoot
    {
        public Thickness Padding { get; set; }

        protected override Thickness SafeAreaPadding => Padding;
    }

    private sealed class CountingRouter : IBackRouter
    {
        public int Calls { get; private set; }

        public bool GoBack()
        {
            Calls++;

            return true;
        }
    }
}
