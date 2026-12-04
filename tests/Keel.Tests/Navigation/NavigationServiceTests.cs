using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

public class NavigationServiceTests
{
    private static ServiceProvider BuildContainer()
    {
        var services = new ServiceCollection();
        services.AddScoped<TestScreen>();
        services.AddScoped<OtherScreen>();
        services.AddScoped<ThrowingScreen>();
        services.AddScoped<TestFragment>();
        services.AddScoped<FragmentService>();
        services.AddScoped<IFragmentService>(provider => provider.GetRequiredService<FragmentService>());
        return services.BuildServiceProvider();
    }

    private static NavigationService CreateNavigation(ServiceProvider container)
    {
        return new NavigationService(container.GetRequiredService<IServiceScopeFactory>(), new ImmediateUiDispatcher());
    }

    [Fact]
    public void NavigateTo_CreatesScreen_AndRaisesNavigated()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);
        List<IViewModel> visited = [];
        navigation.Navigated += visited.Add;

        navigation.NavigateTo<TestScreen>();

        var screen = Assert.IsType<TestScreen>(Assert.Single(visited));
        Assert.Equal(1, screen.Created);
        Assert.False(navigation.CanGoBack);
    }

    [Fact]
    public void NavigateTo_WithoutHistory_DestroysCurrentScreen()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);
        List<IViewModel> visited = [];
        navigation.Navigated += visited.Add;

        navigation.NavigateTo<TestScreen>();
        navigation.NavigateTo<OtherScreen>();

        var first = (TestScreen)visited[0];
        Assert.Equal(1, first.Paused);
        Assert.Equal(1, first.Destroyed);
        Assert.False(navigation.CanGoBack);
    }

    [Fact]
    public void NavigateTo_WithHistory_PausesCurrentScreen_WithoutDestroyingIt()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);
        List<IViewModel> visited = [];
        navigation.Navigated += visited.Add;

        navigation.NavigateTo<TestScreen>(saveHistory: true);
        navigation.NavigateTo<OtherScreen>(saveHistory: true);

        var first = (TestScreen)visited[0];
        Assert.Equal(1, first.Paused);
        Assert.Equal(0, first.Destroyed);
        Assert.True(navigation.CanGoBack);
    }

    [Fact]
    public void CoveredScreen_PausesAndResumesItsFragments()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);
        List<IViewModel> visited = [];
        navigation.Navigated += visited.Add;
        navigation.NavigateTo<TestScreen>(saveHistory: true);
        var first = (TestScreen)visited[0];
        var fragment = first.Services
          .GetRequiredService<IFragmentService>()
          .KeyFragment
          .CreateFragment<TestFragment>("main");

        navigation.NavigateTo<OtherScreen>(saveHistory: true);

        Assert.Equal(1, fragment.Paused);
        Assert.Equal(0, fragment.Destroyed);

        navigation.Back();

        Assert.Equal(1, fragment.Resumed);
        Assert.Equal(0, fragment.Destroyed);
    }

    [Fact]
    public async Task FailedCreation_WithSaveHistoryFalse_KeepsTheCurrentScreen()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);
        navigation.NavigateTo<TestScreen>();
        var current = navigation.Current;

        await Assert.ThrowsAsync<InvalidOperationException>(
          () => navigation.NavigateToAsync<ThrowingScreen>(saveHistory: false));

        Assert.Same(current, navigation.Current);
        Assert.False(navigation.CanGoBack);
    }

    [Fact]
    public void Back_DestroysCurrentScreen_AndResumesPreviousOne()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);
        List<IViewModel> visited = [];
        navigation.Navigated += visited.Add;
        navigation.NavigateTo<TestScreen>(saveHistory: true);
        navigation.NavigateTo<OtherScreen>(saveHistory: true);

        navigation.Back();

        var first = (TestScreen)visited[0];
        var second = (TestScreen)visited[1];
        Assert.Equal(1, second.Paused);
        Assert.Equal(1, second.Destroyed);
        Assert.Equal(1, first.Resumed);
        Assert.Same(first, visited[^1]);
        Assert.False(navigation.CanGoBack);
    }

    [Fact]
    public void Back_OnRootScreen_ThrowsInvalidOperationException()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);
        navigation.NavigateTo<TestScreen>();

        Assert.Throws<InvalidOperationException>(navigation.Back);
    }

    [Fact]
    public void Back_WithoutAnyScreen_ThrowsInvalidOperationException()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);

        Assert.Throws<InvalidOperationException>(navigation.Back);
    }

    [Fact]
    public void Dispose_DestroysScreensOnTheStack()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);
        List<IViewModel> visited = [];
        navigation.Navigated += visited.Add;
        navigation.NavigateTo<TestScreen>(saveHistory: true);
        navigation.NavigateTo<OtherScreen>(saveHistory: true);

        var exception = Record.Exception(navigation.Dispose);

        Assert.Null(exception);
        Assert.Equal(1, ((TestScreen)visited[0]).Destroyed);
        Assert.Equal(1, ((TestScreen)visited[1]).Destroyed);
    }
}


public sealed class ThrowingScreen : TestScreen
{
    public override void OnCreated() => throw new InvalidOperationException("creation failed");
}
