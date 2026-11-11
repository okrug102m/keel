using Keel.Abstractions;
using Keel.Services;
using Keel.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// Covers the failure paths that used to leak a scope or leave the navigation in a half-changed state.
/// </summary>
public class RegressionTests
{
    [Fact]
    public async Task Dialog_HostFailure_DestroysDialog_AndDisposesItsScope()
    {
        var services = new ServiceCollection();
        services.AddScoped<DisposableProbe>();
        using var provider = services.BuildServiceProvider();
        var host = new ThrowingDialogHost();
        var dialogs = new DialogService(provider, host);

        await Assert.ThrowsAsync<InvalidOperationException>(() => dialogs.ShowAsync<ProbeDialog, string>());

        var dialog = Assert.IsType<ProbeDialog>(host.Shown);
        Assert.True(dialog.Destroyed);
        Assert.True(dialog.Probe.Disposed);
    }

    [Fact]
    public async Task Navigate_FailingOnCreatedAsync_RollsBack_AndResumesThePreviousScreen()
    {
        var services = new ServiceCollection();
        services.AddScoped<TestScreen>();
        services.AddScoped<FailingScreen>();
        using var provider = services.BuildServiceProvider();
        var navigation = new NavigationService(provider.GetRequiredService<IServiceScopeFactory>());
        var visited = new List<IViewModel>();
        navigation.Navigated += visited.Add;

        await navigation.NavigateToAsync<TestScreen>();
        var first = Assert.IsType<TestScreen>(visited[0]);

        await Assert.ThrowsAsync<InvalidOperationException>(
          () => navigation.NavigateToAsync<FailingScreen>(saveHistory: true));

        var failed = Assert.IsType<FailingScreen>(visited[1]);
        Assert.Equal(1, failed.Destroyed);
        Assert.Equal(1, first.Paused);
        Assert.Equal(1, first.Resumed);
        Assert.False(navigation.CanGoBack);
        Assert.Same(first, visited[^1]);
    }

    public sealed class FailingScreen : TestScreen
    {
        public override Task OnCreatedAsync(CancellationToken cancellationToken)
        {
            _ = cancellationToken;
            throw new InvalidOperationException("created hook failed");
        }
    }

    public sealed class ProbeDialog : DialogViewModel<string>
    {
        public ProbeDialog(DisposableProbe probe) => Probe = probe;

        public DisposableProbe Probe { get; }

        public bool Destroyed { get; private set; }

        public override void OnDestroy() => Destroyed = true;
    }

    public sealed class DisposableProbe : IDisposable
    {
        public bool Disposed { get; private set; }

        public void Dispose() => Disposed = true;
    }

    private sealed class ThrowingDialogHost : IDialogHost
    {
        public object? Shown { get; private set; }

        public Task ShowAsync(object dialog, CancellationToken cancellationToken)
        {
            _ = cancellationToken;
            Shown = dialog;

            throw new InvalidOperationException("host failed");
        }
    }
}
