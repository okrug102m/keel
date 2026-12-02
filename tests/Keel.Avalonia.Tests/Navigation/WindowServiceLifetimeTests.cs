using Avalonia.Controls;
using Avalonia.Media;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

/// <summary>
/// A window owns the lifetime of the view model it shows: one token, every hook once in order, and the token is
/// cancelled only after the asynchronous destroy hook has finished.
/// </summary>
public class WindowServiceLifetimeTests
{
    [Fact]
    public void ShownWindow_RunsEveryHookOnceInOrder_AndCancelsTheTokenAfterDestroy() => AvaloniaTestHost.Run(() =>
    {
        var services = new ServiceCollection();
        services.AddSingleton<WindowProbe>();
        services.AddSingleton<IViewFactory, BorderViewFactory>();
        using var provider = services.BuildServiceProvider();
        var probe = provider.GetRequiredService<WindowProbe>();
        var service = new WindowService(
          provider.GetRequiredService<IServiceScopeFactory>(),
          provider.GetRequiredService<IViewFactory>(),
          new NoPlacements(),
          new UiDispatcher(),
          supported: true);

        var showing = service.ShowAsync(probe, new WindowOptions { Modal = false });

        Assert.Contains(probe, service.OpenWindows);
        Assert.Equal(["created", "createdAsync"], probe.Log);

        service.Close(probe);
        AvaloniaTestHost.Relay();

        Assert.True(showing.IsCompletedSuccessfully);
        Assert.Equal(
          ["created", "createdAsync", "destroyed", "destroyAsync"],
          probe.Log);
        Assert.False(probe.TokenWasCancelledDuringDestroyAsync);
        Assert.True(probe.LifetimeToken.IsCancellationRequested);
    });

    [Fact]
    public void ShowExistingViewModel_AttachesTheScopeServices() => AvaloniaTestHost.Run(() =>
    {
        var services = new ServiceCollection();
        services.AddSingleton<IViewFactory, BorderViewFactory>();
        using var provider = services.BuildServiceProvider();
        var service = new WindowService(
          provider.GetRequiredService<IServiceScopeFactory>(),
          provider.GetRequiredService<IViewFactory>(),
          new NoPlacements(),
          new UiDispatcher(),
          supported: true);
        var probe = new WindowProbe();

        var showing = service.ShowAsync(probe, new WindowOptions { Modal = false });

        Assert.Same(provider.GetRequiredService<IViewFactory>(), probe.Services.GetService(typeof(IViewFactory)));

        service.Close(probe);
        AvaloniaTestHost.Relay();

        Assert.True(showing.IsCompletedSuccessfully);
    });

    [Fact]
    public void WindowClosedWithoutResult_CompletesTheDialogResult() => AvaloniaTestHost.Run(() =>
    {
        var services = new ServiceCollection();
        services.AddTransient<WindowDialog>();
        using var provider = services.BuildServiceProvider();
        var dialog = provider.GetRequiredService<WindowDialog>();
        var views = new RecordingViewFactory();
        var service = new WindowService(
          provider.GetRequiredService<IServiceScopeFactory>(),
          views,
          new NoPlacements(),
          new UiDispatcher(),
          supported: true);

        var showing = service.ShowDialogAsync<string>(dialog);
        var window = Assert.IsAssignableFrom<Window>(global::Avalonia.Controls.TopLevel.GetTopLevel(views.View!));

        window.Close();
        AvaloniaTestHost.Relay();

        Assert.True(showing.IsCompletedSuccessfully);
        Assert.Null(showing.Result);
        Assert.True(dialog.Result.IsCompletedSuccessfully);
        Assert.Null(dialog.Result.Result);
    });

    public sealed class WindowDialog : DialogViewModel<string>;

    public sealed class WindowProbe : ViewModel
    {
        public List<string> Log { get; } = [];

        public bool TokenWasCancelledDuringDestroyAsync { get; private set; }

        public override void OnCreated() => Log.Add("created");

        public override Task OnCreatedAsync(CancellationToken cancellationToken)
        {
            Assert.False(cancellationToken.IsCancellationRequested);
            Log.Add("createdAsync");

            return Task.CompletedTask;
        }

        public override void OnDestroy() => Log.Add("destroyed");

        public override Task OnDestroyAsync(CancellationToken cancellationToken)
        {
            TokenWasCancelledDuringDestroyAsync = cancellationToken.IsCancellationRequested;
            Log.Add("destroyAsync");

            return Task.CompletedTask;
        }
    }

    private sealed class BorderViewFactory : IViewFactory
    {
        public Type? ResolveViewType(Type viewModelType) => null;

        public object Create(object viewModel)
        {
            return new Border { DataContext = viewModel, Background = Brushes.Transparent };
        }
    }

    private sealed class RecordingViewFactory : IViewFactory
    {
        public Control? View { get; private set; }

        public Type? ResolveViewType(Type viewModelType) => null;

        public object Create(object viewModel)
        {
            View = new Border { DataContext = viewModel, Background = Brushes.Transparent };

            return View;
        }
    }

    private sealed class NoPlacements : IWindowPlacementStore
    {
        public WindowPlacementState? TryGet(string id) => null;

        public void Save(string id, WindowPlacementState state)
        {
            _ = id;
            _ = state;
        }
    }
}
