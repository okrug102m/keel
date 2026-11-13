using Keel.Abstractions;
using Keel.Services;
using Keel.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

public class NavigationGuardTests
{
    private static ServiceProvider BuildContainer()
    {
        var services = new ServiceCollection();
        services.AddScoped<PlainScreen>();
        services.AddScoped<EditableScreen>();

        return services.BuildServiceProvider();
    }

    private static NavigationService CreateNavigation(ServiceProvider container, out List<IViewModel> visited)
    {
        var navigation = new NavigationService(container.GetRequiredService<IServiceScopeFactory>());
        var screens = new List<IViewModel>();
        navigation.Navigated += screens.Add;
        visited = screens;

        return navigation;
    }

    [Fact]
    public void Back_WhenTheGuardRefuses_KeepsTheScreenAndTheHistory()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container, out var visited);

        navigation.NavigateTo<PlainScreen>(saveHistory: true);
        navigation.NavigateTo<EditableScreen>(saveHistory: true);

        var editable = (EditableScreen)visited[^1];
        editable.AllowLeave = false;

        navigation.Back();

        Assert.Same(editable, navigation.Current);
        Assert.True(navigation.CanGoBack);
        Assert.Equal(0, editable.Destroyed);
        Assert.Equal(0, editable.Paused);
    }

    [Fact]
    public void Back_WhenTheGuardAgrees_ClosesTheScreen()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container, out var visited);

        navigation.NavigateTo<PlainScreen>(saveHistory: true);
        navigation.NavigateTo<EditableScreen>(saveHistory: true);

        var editable = (EditableScreen)visited[^1];

        navigation.Back();

        Assert.IsType<PlainScreen>(navigation.Current);
        Assert.Equal(1, editable.Destroyed);
    }

    [Fact]
    public void TryGoBack_WhenTheGuardRefuses_ReportsHandledAndKeepsTheScreen()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container, out var visited);

        navigation.NavigateTo<PlainScreen>(saveHistory: true);
        navigation.NavigateTo<EditableScreen>(saveHistory: true);

        var editable = (EditableScreen)visited[^1];
        editable.AllowLeave = false;

        var handled = navigation.TryGoBack();

        Assert.True(handled);
        Assert.Same(editable, navigation.Current);
    }

    [Fact]
    public void NavigateTo_WhenTheGuardRefuses_KeepsTheCurrentScreen()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container, out var visited);

        navigation.NavigateTo<EditableScreen>();
        var editable = (EditableScreen)visited[^1];
        editable.AllowLeave = false;

        navigation.NavigateTo<PlainScreen>();

        Assert.Same(editable, navigation.Current);
        Assert.Equal(0, editable.Destroyed);
        Assert.Single(visited);
    }

    [Fact]
    public async Task NavigateToAsync_WhenTheGuardAgrees_ReplacesTheScreen()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container, out var visited);

        navigation.NavigateTo<EditableScreen>();

        await navigation.NavigateToAsync<PlainScreen>();

        Assert.IsType<PlainScreen>(navigation.Current);
        Assert.Equal(1, ((EditableScreen)visited[0]).Destroyed);
    }
}

public sealed class PlainScreen : ViewModel
{
}

public sealed class EditableScreen : ViewModel, INavigationGuard
{
    public bool AllowLeave { get; set; } = true;

    public int Paused { get; private set; }

    public int Destroyed { get; private set; }

    public Task<bool> CanLeaveAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(AllowLeave);
    }

    public override void OnPause() => Paused++;

    public override void OnDestroy() => Destroyed++;
}
