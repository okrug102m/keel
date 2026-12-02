using Avalonia.Controls;
using Avalonia.Media;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

/// <summary>
/// The Avalonia hosts own the view models and the tasks that represent a closed overlay or window. A host that
/// keeps either after the close is a leak, so the test repeats the whole open/close cycle and collects.
/// </summary>
public class LeakTests
{
    [Fact]
    public void Overlays_ReleaseAThousandScreensAndTheirTasks() => AvaloniaTestHost.Run(() =>
    {
        var references = CreateAndDropOverlays(1_000);

        Collect();

        AssertCollected(references);
    });

    [Fact]
    public void Windows_ReleaseAThousandScreensAndTheirTasks() => AvaloniaTestHost.Run(() =>
    {
        var references = CreateAndDropWindows(1_000);

        Collect();

        AssertCollected(references);
    });

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<TrackedReference> CreateAndDropOverlays(int count)
    {
        var host = new OverlayHost();
        var services = new ServiceCollection();
        services.AddTransient<LeakOverlay>();
        services.AddSingleton<IViewFactory, BorderViewFactory>();

        using var provider = services.BuildServiceProvider();
        var overlays = new OverlayService(
          provider.GetRequiredService<IServiceScopeFactory>(),
          provider.GetRequiredService<IViewFactory>(),
          new UiDispatcher());
        overlays.Attach(host);

        var references = new List<TrackedReference>(count * 3);

        for (var index = 0; index < count; index++)
        {
            var showing = overlays.ShowAsync<LeakOverlay, object>();
            var view = Assert.IsType<Border>(host.Children.Single(child => child.DataContext is LeakOverlay));
            var viewModel = Assert.IsType<LeakOverlay>(view.DataContext);

            references.Add(new TrackedReference("overlay-view-model", new WeakReference(viewModel)));
            references.Add(new TrackedReference("overlay-signal", new WeakReference(viewModel.Signal)));
            references.Add(new TrackedReference("overlay-task", new WeakReference(showing)));

            overlays.Close(viewModel);
            AvaloniaTestHost.Relay();

            Assert.True(showing.IsCompletedSuccessfully);

            viewModel = null!;
            showing = null!;
        }

        return references;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static List<TrackedReference> CreateAndDropWindows(int count)
    {
        var services = new ServiceCollection();
        services.AddTransient<LeakWindow>();
        services.AddSingleton<IViewFactory, BorderViewFactory>();

        using var provider = services.BuildServiceProvider();
        var windows = new WindowService(
          provider.GetRequiredService<IServiceScopeFactory>(),
          provider.GetRequiredService<IViewFactory>(),
          new NoPlacements(),
          new UiDispatcher(),
          supported: true);

        var references = new List<TrackedReference>(count * 3);

        for (var index = 0; index < count; index++)
        {
            var showing = windows.ShowAsync<LeakWindow>();
            var viewModel = Assert.IsType<LeakWindow>(windows.OpenWindows.Single());

            references.Add(new TrackedReference("window-view-model", new WeakReference(viewModel)));
            references.Add(new TrackedReference("window-signal", new WeakReference(viewModel.Signal)));
            references.Add(new TrackedReference("window-task", new WeakReference(showing)));

            Assert.True(windows.Close(viewModel));
            AvaloniaTestHost.Relay();

            Assert.True(showing.IsCompletedSuccessfully);

            viewModel = null!;
            showing = null!;
        }

        // The last Close may have queued its removal from the window list; run the dispatcher once more
        // before the caller collects.
        AvaloniaTestHost.Relay();

        return references;
    }

    private static void AssertCollected(List<TrackedReference> references)
    {
        var alive = new List<string>();

        for (var index = 0; index < references.Count; index++)
        {
            if (references[index].Reference.IsAlive)
            {
                alive.Add($"{index}: {references[index].Name}");
            }
        }

        Assert.True(alive.Count == 0, "Still alive: " + string.Join(", ", alive));
    }

    private static void Collect()
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        GC.Collect();
    }

    private readonly record struct TrackedReference(string Name, WeakReference Reference);

    private sealed class BorderViewFactory : IViewFactory
    {
        public Type? ResolveViewType(Type viewModelType) => null;

        public object Create(object viewModel)
        {
            return new Border { DataContext = viewModel, Background = Brushes.Transparent };
        }
    }

    private sealed class NoPlacements : IWindowPlacementStore
    {
        public WindowPlacementState? TryGet(string id)
        {
            _ = id;
            return null;
        }

        public void Save(string id, WindowPlacementState state)
        {
            _ = id;
            _ = state;
        }
    }
}

public sealed class LeakOverlay : ViewModel
{
    public TaskCompletionSource Signal { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}

public sealed class LeakWindow : ViewModel
{
    public TaskCompletionSource Signal { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}
