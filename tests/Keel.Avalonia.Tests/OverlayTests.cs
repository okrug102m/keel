using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Keel.Abstractions;
using Keel.Models;
using Keel.Services;
using Keel.Testing;
using Keel.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

/// <summary>
/// Placement, live re-placement and the system picture-in-picture seam of the overlay stack. Everything runs
/// headless on a single view, which is the mobile shape: no window, no screens, no desktop APIs.
/// </summary>
public class OverlayTests
{
    [Fact]
    public void Fill_CoversTheHostAndFollowsAResize() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        var content = Show(host, new OverlayOptions { Placement = OverlayPlacement.Fill, Modal = false });

        Arrange(host, 400, 300);
        Assert.Equal(new Rect(0, 0, 400, 300), content.Bounds);

        Arrange(host, 520, 380);
        Assert.Equal(new Rect(0, 0, 520, 380), content.Bounds);
    });

    [Fact]
    public void Corner_UsesTheInset() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        var content = Show(
          host,
          new OverlayOptions
          {
              Placement = OverlayPlacement.BottomRight,
              Inset = 12,
              Modal = false,
          },
          width: 120,
          height: 90);

        Arrange(host, 400, 300);

        Assert.Equal(new Rect(400 - 12 - 120, 300 - 12 - 90, 120, 90), content.Bounds);
    });

    [Fact]
    public void EveryCorner_IsAnchoredToItsOwnEdge() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        var topLeft = Show(host, Corner(OverlayPlacement.TopLeft), width: 50, height: 40);
        var topRight = Show(host, Corner(OverlayPlacement.TopRight), width: 50, height: 40);
        var bottomLeft = Show(host, Corner(OverlayPlacement.BottomLeft), width: 50, height: 40);
        var bottomRight = Show(host, Corner(OverlayPlacement.BottomRight), width: 50, height: 40);

        Arrange(host, 300, 200);

        Assert.Equal(new Rect(10, 10, 50, 40), topLeft.Bounds);
        Assert.Equal(new Rect(240, 10, 50, 40), topRight.Bounds);
        Assert.Equal(new Rect(10, 150, 50, 40), bottomLeft.Bounds);
        Assert.Equal(new Rect(240, 150, 50, 40), bottomRight.Bounds);
    });

    [Fact]
    public void Update_MovesTheSameViewFromFillToACorner() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        var viewModel = new object();
        var content = new Border { DataContext = viewModel };
        host.Show(content, new OverlayOptions { Placement = OverlayPlacement.Fill, Modal = false }, () => { });
        Arrange(host, 400, 300);

        var updated = host.Update(
          content,
          new OverlayOptions
          {
              Placement = OverlayPlacement.BottomRight,
              Width = 160,
              Height = 100,
              Inset = 12,
              Modal = false,
          });

        Arrange(host, 400, 300);

        Assert.True(updated);
        Assert.Same(viewModel, content.DataContext);
        Assert.Contains(content, host.Children);
        Assert.Equal(new Rect(400 - 12 - 160, 300 - 12 - 100, 160, 100), content.Bounds);
    });

    [Fact]
    public void Update_OfAnUnknownOverlay_ReportsFalse() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();

        Assert.False(host.Update(new Border(), new OverlayOptions()));
    });

    [Fact]
    public void Service_Update_KeepsTheViewAndReportsSuccess() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        using var provider = CreateProvider();
        var overlays = CreateService(provider);
        overlays.Attach(host);

        var viewModel = new object();
        var task = overlays.ShowAsync<object, object>(viewModel, new OverlayOptions { Modal = false });
        Arrange(host, 400, 300);

        var content = host.Children.OfType<Border>().Single(child => ReferenceEquals(child.DataContext, viewModel));

        Assert.True(overlays.Update(viewModel, Corner(OverlayPlacement.BottomRight, width: 120, height: 90)));
        Arrange(host, 400, 300);

        Assert.Contains(content, host.Children);
        Assert.Equal(new Rect(400 - 10 - 120, 300 - 10 - 90, 120, 90), content.Bounds);

        overlays.Close(viewModel);
        Pump();

        Assert.True(task.IsCompleted);
    });

    [Fact]
    public void Service_CloseTop_ClosesTheLastOverlayOnly() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        using var provider = CreateProvider();
        var overlays = CreateService(provider);
        overlays.Attach(host);

        var first = overlays.ShowAsync<object, object>(new object(), new OverlayOptions { Modal = false });
        var second = overlays.ShowAsync<object, object>(new object(), new OverlayOptions { Modal = false });

        overlays.CloseTop();
        Pump();

        Assert.True(second.IsCompleted);
        Assert.False(first.IsCompleted);

        overlays.CloseTop();
        Pump();

        Assert.True(first.IsCompleted);
        Assert.False(overlays.IsOpen);
    });

    [Fact]
    public void OpeningAnOverlayFromAnotherThread_RunsOnTheUiThread() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        using var provider = CreateProvider();
        var dispatcher = new RecordingUiDispatcher();
        var overlays = new OverlayService(provider, provider.GetRequiredService<IViewFactory>(), dispatcher);
        overlays.Attach(host);

        var viewModel = new object();
        var task = overlays.ShowAsync<object, object>(viewModel);

        // Nothing touches the tree until the UI thread runs the work that was queued for it.
        Assert.Empty(host.Children);
        Assert.False(task.IsCompleted);

        dispatcher.RunPending();

        Assert.Contains(host.Children, child => ReferenceEquals(child.DataContext, viewModel));

        var posted = dispatcher.Posted;
        Assert.True(overlays.Update(viewModel, Corner(OverlayPlacement.BottomRight)));
        Assert.True(dispatcher.Posted > posted);
    });

    [Fact]
    public void ModalOverlay_FocusesItsFirstFieldAndGivesTheFocusBack() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        var behind = new TextBox();
        host.Children.Add(behind);
        var window = AvaloniaTestHost.Show(host);

        try
        {
            behind.Focus();
            Assert.True(behind.IsFocused);

            var field = new TextBox();
            var dialog = new StackPanel { Children = { new TextBlock(), field } };

            host.Show(dialog, new OverlayOptions { Modal = true }, () => { });

            Assert.True(field.IsFocused);
            Assert.Equal(KeyboardNavigationMode.Cycle, KeyboardNavigation.GetTabNavigation(dialog));
            Assert.False(dialog.Focusable);

            host.Hide(dialog);
            AvaloniaTestHost.Relay();

            Assert.True(behind.IsFocused);
            Assert.Equal(KeyboardNavigationMode.Continue, KeyboardNavigation.GetTabNavigation(dialog));
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void NonModalOverlay_DoesNotTakeTheFocus() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        var behind = new TextBox();
        host.Children.Add(behind);
        var window = AvaloniaTestHost.Show(host);

        try
        {
            behind.Focus();
            var corner = new Border();

            host.Show(corner, Corner(OverlayPlacement.BottomRight), () => { });

            Assert.True(behind.IsFocused);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void DetachingTheHostClosesTheOverlaysItDrew() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        using var provider = CreateProvider();
        var overlays = CreateService(provider);
        overlays.Attach(host);

        var task = overlays.ShowAsync<object, object>(new object(), new OverlayOptions { Modal = false });

        host.Detach(overlays);
        Pump();

        // The caller of a window that is gone must not wait forever, and the entry must not keep the view alive.
        Assert.True(task.IsCompleted);
        Assert.Null(task.Result);
        Assert.False(overlays.IsOpen);
        Assert.Empty(host.Children);
    });

    [Fact]
    public void TopMost_StaysAboveAnOverlayOpenedLater() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        Show(host, Corner(OverlayPlacement.BottomRight));
        var pinned = Show(host, Corner(OverlayPlacement.TopRight) with { TopMost = true });
        var later = Show(host, Corner(OverlayPlacement.BottomLeft));

        Assert.True(host.Children.IndexOf(pinned) > host.Children.IndexOf(later));
    });

    [Fact]
    public void SafeArea_KeepsTheCornerOverlayClear() => AvaloniaTestHost.Run(() =>
    {
        var host = new SafeAreaHost();
        var content = Show(host, Corner(OverlayPlacement.BottomRight), width: 120, height: 90);

        Arrange(host, 400, 300);

        Assert.Equal(new Rect(400 - 30 - 10 - 120, 300 - 40 - 10 - 90, 120, 90), content.Bounds);
    });

    [Fact]
    public void IgnoreSafeArea_PutsTheOverlayToTheEdge() => AvaloniaTestHost.Run(() =>
    {
        var host = new SafeAreaHost();
        var content = Show(
          host,
          Corner(OverlayPlacement.BottomRight) with { IgnoreSafeArea = true },
          width: 120,
          height: 90);

        Arrange(host, 400, 300);

        Assert.Equal(new Rect(400 - 10 - 120, 300 - 10 - 90, 120, 90), content.Bounds);
    });

    [Fact]
    public void DraggedOverlay_StaysInsideTheHost()
    {
        var box = OverlayLayout.Place(
          OverlayPlacement.BottomRight,
          400,
          300,
          default,
          12,
          120,
          90,
          null,
          null,
          new OverlayBox(-500, 900, 120, 90));

        Assert.Equal(0, box.X);
        Assert.Equal(300 - 90, box.Y);
    }

    [Fact]
    public void ReleasedOverlay_SnapsToTheNearestCorner()
    {
        Assert.Equal(OverlayPlacement.TopLeft, OverlayLayout.NearestCorner(new OverlayBox(10, 10, 100, 80), 400, 300));
        Assert.Equal(OverlayPlacement.BottomLeft, OverlayLayout.NearestCorner(new OverlayBox(10, 200, 100, 80), 400, 300));
        Assert.Equal(OverlayPlacement.TopRight, OverlayLayout.NearestCorner(new OverlayBox(280, 10, 100, 80), 400, 300));
        Assert.Equal(OverlayPlacement.BottomRight, OverlayLayout.NearestCorner(new OverlayBox(280, 200, 100, 80), 400, 300));
    }

    [Fact]
    public void Attach_ConnectsTheHostToTheServiceOfTheApplication() => AvaloniaTestHost.Run(() =>
    {
        var application = (TestApp)Application.Current!;
        var overlays = application.AppContainer!.GetRequiredService<IOverlayService>();
        var host = new OverlayHost();

        host.Attach(overlays);
        var task = overlays.ShowAsync<object, object>(new object(), new OverlayOptions { Modal = false });

        Assert.NotEmpty(host.Children);

        overlays.CloseTop();
        Pump();

        Assert.True(task.IsCompleted);
    });

    [Fact]
    public void PictureInPicture_IsUnsupportedOnTheDesktop()
    {
        var host = new UnsupportedPictureInPictureHost();

        Assert.False(host.IsSupported);
        Assert.False(host.TryEnter(new object()));
        host.Exit();
    }

    [Fact]
    public void PictureInPicture_IsRegisteredByThePlatform() => AvaloniaTestHost.Run(() =>
    {
        var application = (TestApp)Application.Current!;

        var host = application.AppContainer!.GetRequiredService<IPictureInPictureHost>();

        Assert.IsType<UnsupportedPictureInPictureHost>(host);
    });

    private static void Pump()
    {
        // The completion of ShowAsync waits for the dispatcher: without pumping the tasks the continuations have not run.
        Dispatcher.UIThread.RunJobs();
    }

    private static OverlayOptions Corner(OverlayPlacement placement) => new()
    {
        Placement = placement,
        Inset = 10,
        Modal = false,
    };

    private static OverlayOptions Corner(OverlayPlacement placement, double width, double height)
    {
        return Corner(placement) with { Width = width, Height = height };
    }

    private static Border Show(OverlayHost host, OverlayOptions options, double? width = null, double? height = null)
    {
        var content = new Border();

        if (width is { } explicitWidth)
        {
            content.Width = explicitWidth;
        }

        if (height is { } explicitHeight)
        {
            content.Height = explicitHeight;
        }

        host.Show(content, options, () => { });

        return content;
    }

    private static void Arrange(OverlayHost host, double width, double height)
    {
        host.Measure(new Size(width, height));
        host.Arrange(new Rect(0, 0, width, height));
    }

    private static ServiceProvider CreateProvider()
    {
        return new ServiceCollection()
          .AddSingleton<IViewFactory, BorderViewFactory>()
          .BuildServiceProvider();
    }

    private static OverlayService CreateService(ServiceProvider provider)
    {
        return new OverlayService(provider, provider.GetRequiredService<IViewFactory>(), new UiDispatcher());
    }

    /// <summary>
    /// Every view model gets a plain border that carries it as a data context, so a test can find the view and
    /// check that it was not recreated.
    /// </summary>
    private sealed class BorderViewFactory : IViewFactory
    {
        public Type? ResolveViewType(Type viewModelType) => null;

        public object Create(object viewModel)
        {
            return new Border { DataContext = viewModel, Background = Brushes.Transparent };
        }
    }

    /// <summary>
    /// Host with a notch on the left and the top and a system bar on the right and the bottom.
    /// </summary>
    private sealed class SafeAreaHost : OverlayHost
    {
        protected override Thickness SafeAreaPadding => new(10, 20, 30, 40);
    }
}
