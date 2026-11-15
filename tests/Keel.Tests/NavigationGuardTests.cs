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
        services.AddScoped<SlowGuardScreen>();

        return services.BuildServiceProvider();
    }

    private static NavigationService CreateNavigation(ServiceProvider container, out List<IViewModel> visited)
    {
        var navigation = new NavigationService(container.GetRequiredService<IServiceScopeFactory>());
        List<IViewModel> screens = [];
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

    [Fact]
    public async Task Back_WithAGuardThatWaits_ReturnsWithoutBlockingTheThread()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container, out var visited);

        navigation.NavigateTo<PlainScreen>(saveHistory: true);
        navigation.NavigateTo<SlowGuardScreen>(saveHistory: true);

        var slow = (SlowGuardScreen)visited[^1];

        // The synchronous call does not wait for the answer: the thread the UI lives on stays free.
        navigation.Back();

        Assert.Same(slow, navigation.Current);

        slow.Answer.SetResult(true);

        // The screen becomes current first and is destroyed on the same continuation, so wait for both.
        await WaitUntilAsync(() => navigation.Current is PlainScreen && slow.Destroyed == 1);

        Assert.Equal(1, slow.Destroyed);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);

        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException("The navigation did not finish in time.");
            }

            await Task.Delay(10);
        }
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

/// <summary>
/// Guard whose answer arrives later, like a dialog: it proves that a synchronous call does not wait for it.
/// </summary>
public sealed class SlowGuardScreen : ViewModel, INavigationGuard
{
    public TaskCompletionSource<bool> Answer { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public int Destroyed { get; private set; }

    public Task<bool> CanLeaveAsync(CancellationToken cancellationToken = default) => Answer.Task;

    public override void OnDestroy() => Destroyed++;
}
