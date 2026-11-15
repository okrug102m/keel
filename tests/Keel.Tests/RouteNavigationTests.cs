using Keel.Abstractions;
using Keel.Attributes;
using Keel.Extensions;
using Keel.Services;
using Keel.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

public class RouteNavigationTests
{
    [Fact]
    public async Task AKnownRoute_ReachesTheScreen()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);

        var moved = await navigation.NavigateToAsync("orders", 42);

        Assert.True(moved);
        var screen = Assert.IsType<OrderScreen>(navigation.Current);
        Assert.Equal(42, screen.Parameter);
    }

    [Fact]
    public async Task AnUnknownRoute_ReportsThatNothingMoved()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);

        var moved = await navigation.NavigateToAsync("nothing-like-this");

        Assert.False(moved);
        Assert.Null(navigation.Current);
    }

    [Fact]
    public async Task TheRouteTable_IsTheGeneratedOne()
    {
        using var container = BuildContainer();
        var table = container.GetRequiredService<IRouteTable>();

        Assert.IsType<Keel.Generated.KeelRegistration.KeelRoutes>(table);
        Assert.True(table.TryResolve("orders", out var type));
        Assert.Equal(typeof(OrderScreen), type);
        Assert.False(table.TryResolve("Orders", out _));
    }

    [Fact]
    public async Task GoingBack_AfterARoute_ReturnsToTheFirstScreen()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);

        await navigation.NavigateToAsync<HomeScreen>();
        await navigation.NavigateToAsync("orders", saveHistory: true);

        Assert.True(navigation.TryGoBack());
        Assert.IsType<HomeScreen>(navigation.Current);
    }

    /// <summary>
    /// The container of an application: the framework registers its fallbacks, the generated registration adds
    /// the screens and the route table of this assembly.
    /// </summary>
    private static ServiceProvider BuildContainer()
    {
        var services = new ServiceCollection();

        services.AddKeel();
        _ = Keel.Generated.KeelRegistration.Instance.Register(services);

        return services.BuildServiceProvider();
    }

    private static NavigationService CreateNavigation(ServiceProvider container)
    {
        return new NavigationService(
          container.GetRequiredService<IServiceScopeFactory>(),
          container.GetRequiredService<IRouteTable>());
    }

    public sealed class HomeScreen : ViewModel
    {
    }

    [Route("orders")]
    public sealed class OrderScreen : ViewModel, INavigationAware
    {
        public object? Parameter { get; private set; }

        public void OnNavigatedTo(object? parameter) => Parameter = parameter;

        public void OnNavigatedFrom()
        {
        }

        public void OnNavigatedBack(object? result)
        {
        }
    }
}
