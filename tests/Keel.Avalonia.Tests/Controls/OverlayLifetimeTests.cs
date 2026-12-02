using Avalonia.Controls;
using Avalonia.Media;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

/// <summary>
/// An overlay resolved by the service is created and destroyed by it: the same token and the same ordered hooks
/// as a screen, a dialog or a window. A view model passed in by the caller keeps its own lifetime.
/// </summary>
public class OverlayLifetimeTests
{
    [Fact]
    public void ResolvedOverlay_RunsEveryHookOnceInOrder_AndCancelsTheTokenAfterDestroy() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        var services = new ServiceCollection();
        services.AddSingleton<OverlayProbe>();
        services.AddSingleton<IViewFactory, BorderViewFactory>();
        using var provider = services.BuildServiceProvider();
        var probe = provider.GetRequiredService<OverlayProbe>();
        var overlays = new OverlayService(
          provider.GetRequiredService<IServiceScopeFactory>(),
          provider.GetRequiredService<IViewFactory>(),
          new UiDispatcher());
        overlays.Attach(host);

        var showing = overlays.ShowAsync<OverlayProbe, object>();

        Assert.Equal(["created", "createdAsync"], probe.Log);

        overlays.Close(probe);
        AvaloniaTestHost.Relay();

        Assert.True(showing.IsCompletedSuccessfully);
        Assert.Equal(
          ["created", "createdAsync", "destroyed", "destroyAsync"],
          probe.Log);
        Assert.False(probe.TokenWasCancelledDuringDestroyAsync);
        Assert.True(probe.LifetimeToken.IsCancellationRequested);
    });

    [Fact]
    public void DetachingTheHost_CompletesOpenOverlays() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        var services = new ServiceCollection();
        services.AddTransient<OverlayProbe>();
        services.AddSingleton<IViewFactory, BorderViewFactory>();
        using var provider = services.BuildServiceProvider();
        var overlays = new OverlayService(
          provider.GetRequiredService<IServiceScopeFactory>(),
          provider.GetRequiredService<IViewFactory>(),
          new UiDispatcher());
        overlays.Attach(host);

        var showing = overlays.ShowAsync<OverlayProbe, object>();

        overlays.Detach(host);
        AvaloniaTestHost.Relay();

        Assert.True(showing.IsCompletedSuccessfully);
        Assert.Null(showing.Result);
    });

    [Fact]
    public void ClosingOverlayWithoutResult_CompletesTheDialogResult() => AvaloniaTestHost.Run(() =>
    {
        var host = new OverlayHost();
        var services = new ServiceCollection();
        services.AddTransient<ResultOverlay>();
        services.AddSingleton<IViewFactory, BorderViewFactory>();
        using var provider = services.BuildServiceProvider();
        var overlays = new OverlayService(
          provider.GetRequiredService<IServiceScopeFactory>(),
          provider.GetRequiredService<IViewFactory>(),
          new UiDispatcher());
        overlays.Attach(host);

        var showing = overlays.ShowAsync<ResultOverlay, string>();
        var viewModel = Assert.IsType<ResultOverlay>(host.Children.Single(child => child.DataContext is ResultOverlay).DataContext);

        overlays.Close(viewModel);
        AvaloniaTestHost.Relay();

        Assert.True(showing.IsCompletedSuccessfully);
        Assert.True(viewModel.Result.IsCompletedSuccessfully);
        Assert.Null(viewModel.Result.Result);
        Assert.Null(showing.Result);
    });

    public sealed class ResultOverlay : DialogViewModel<string>;

    public sealed class OverlayProbe : ViewModel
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
}
