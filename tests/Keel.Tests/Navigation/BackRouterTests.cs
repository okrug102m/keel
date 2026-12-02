using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// The chain a system back request walks: the overlay on top, then the nested stack of the current screen,
/// then the root one.
/// </summary>
public class BackRouterTests
{
    private static ServiceProvider BuildContainer()
    {
        var services = new ServiceCollection();
        services.AddScoped<ChatsScreen>();
        services.AddScoped<DetailScreen>();
        services.AddScoped<ShellScreen>();

        return services.BuildServiceProvider();
    }

    private static NavigationService CreateNavigation(ServiceProvider container)
    {
        return new NavigationService(container.GetRequiredService<IServiceScopeFactory>(), new ImmediateUiDispatcher());
    }

    [Fact]
    public void GoBack_ClosesTheTopOverlayFirst()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);
        navigation.NavigateTo<ShellScreen>();
        var overlays = new FakeOverlayService { IsOpen = true };
        var router = new BackRouter(overlays, navigation);

        Assert.True(router.GoBack());

        Assert.Equal(1, overlays.Closed);
        Assert.IsType<ShellScreen>(navigation.Current);
    }

    [Fact]
    public void GoBack_GoesBackInTheNestedStackBeforeTheRootOne()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);
        navigation.NavigateTo<ShellScreen>(saveHistory: true);
        var workspace = navigation.CreateScope();
        workspace.NavigateTo<ChatsScreen>(saveHistory: true);
        workspace.NavigateTo<DetailScreen>(saveHistory: true);
        var router = new BackRouter(new FakeOverlayService(), navigation);

        Assert.True(router.GoBack());

        Assert.IsType<ChatsScreen>(workspace.Current);
        Assert.IsType<ShellScreen>(navigation.Current);
    }

    [Fact]
    public void GoBack_UsesTheRootStackWhenTheNestedOneHasNothingLeft()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);
        navigation.NavigateTo<ShellScreen>(saveHistory: true);
        navigation.NavigateTo<DetailScreen>(saveHistory: true);
        var workspace = navigation.CreateScope();
        workspace.NavigateTo<ChatsScreen>();
        var router = new BackRouter(new FakeOverlayService(), navigation);

        Assert.True(router.GoBack());

        Assert.IsType<ShellScreen>(navigation.Current);
    }

    [Fact]
    public void GoBack_ReportsFalseWhenThereIsNothingToClose()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);
        navigation.NavigateTo<ShellScreen>();
        var router = new BackRouter(new FakeOverlayService(), navigation);

        Assert.False(router.GoBack());
        Assert.IsType<ShellScreen>(navigation.Current);
    }

    [Fact]
    public void TryGoBack_DefaultImplementation_WorksForAThirdPartyStack()
    {
        INavigationService navigation = new FakeNavigationService();

        Assert.False(navigation.TryGoBack());

        ((FakeNavigationService)navigation).CanGoBack = true;

        Assert.True(navigation.TryGoBack());
        Assert.Equal(1, ((FakeNavigationService)navigation).BackCalls);
    }

    /// <summary>
    /// Overlay service with nothing drawn: only the two members the router uses answer.
    /// </summary>
    private sealed class FakeOverlayService : IOverlayService
    {
        public bool IsOpen { get; set; }

        public int Closed { get; private set; }

        public Task<TResult?> ShowAsync<TViewModel, TResult>(
          OverlayOptions? options = null,
          CancellationToken cancellationToken = default)
          where TViewModel : class
        {
            return Task.FromResult(default(TResult));
        }

        public Task<TResult?> ShowAsync<TViewModel, TResult>(
          TViewModel viewModel,
          OverlayOptions? options = null,
          CancellationToken cancellationToken = default)
          where TViewModel : class
        {
            return Task.FromResult(default(TResult));
        }

        public void Close(object viewModel, object? result = null)
        {
        }

        public void CloseTop() => Closed++;

        public bool Update(object viewModel, OverlayOptions options) => false;

        public bool TryCloseTopOnEscape(IOverlayHost host) => false;

        public void AttachHost(IOverlayHost host)
        {
        }

        public void DetachHost(IOverlayHost host)
        {
        }
    }
}
