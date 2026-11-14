using Keel.Abstractions;
using Keel.Services;
using Keel.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

public class NavigationParameterTests
{
    [Fact]
    public void NavigateTo_PassesTheParameterToTheScreen()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);

        var screen = Navigate<ParameterScreen>(navigation, "order-42");

        Assert.Equal("order-42", screen.Parameter);
    }

    [Fact]
    public void NavigateTo_WithoutParameter_PassesNull()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);

        Assert.Null(Navigate<ParameterScreen>(navigation).Parameter);
    }

    [Fact]
    public void Back_PassesTheResultToThePreviousScreen()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);

        var screen = Navigate<ParameterScreen>(navigation);
        navigation.NavigateTo<ResultScreen>(saveHistory: true);
        navigation.Back("done");

        Assert.Equal("done", screen.Result);
        Assert.Equal(1, screen.NavigatedFrom);
    }

    [Fact]
    public void Covering_PausesTheScreen()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);

        var screen = Navigate<ParameterScreen>(navigation);
        navigation.NavigateTo<ResultScreen>(saveHistory: true);

        Assert.Equal(1, screen.NavigatedFrom);
    }

    [Fact]
    public async Task NavigateToAsync_WaitsForOnCreatedAsync()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);
        var gate = new TaskCompletionSource();
        var started = new TaskCompletionSource();

        navigation.Navigated += viewModel =>
        {
            if (viewModel is AsyncScreen screen)
            {
                screen.CreatedGate = gate;
                started.TrySetResult();
            }
        };

        var navigating = navigation.NavigateToAsync<AsyncScreen>();
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));

        await Task.Delay(20);
        Assert.False(navigating.IsCompleted);

        gate.SetResult();
        await navigating.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task NavigateToAsync_PassesTheParameter()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);

        ParameterScreen? screen = null;
        navigation.Navigated += viewModel => screen = viewModel as ParameterScreen;

        await navigation.NavigateToAsync<ParameterScreen>("typed");

        Assert.Equal("typed", screen!.Parameter);
    }

    [Fact]
    public void LifetimeToken_IsCancelled_WhenTheScreenIsDestroyed()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);
        var screen = Navigate<ParameterScreen>(navigation);

        navigation.NavigateTo<ResultScreen>();

        Assert.True(screen.LifetimeToken.IsCancellationRequested);
    }

    [Fact]
    public async Task OnDestroyAsync_SeesALiveToken()
    {
        using var container = BuildContainer();
        var navigation = CreateNavigation(container);
        navigation.NavigateTo<ResultScreen>();
        var screen = Navigate<AsyncScreen>(navigation, saveHistory: true);

        var destroyed = new TaskCompletionSource();
        screen.DestroyedSignal = destroyed;

        await navigation.BackAsync();

        Assert.False(screen.DestroyedWithCancelledToken);
        Assert.True(destroyed.Task.IsCompleted);
        Assert.True(screen.LifetimeToken.IsCancellationRequested);
    }

    private static T Navigate<T>(INavigationService navigation, object? parameter = null, bool saveHistory = false)
      where T : class, IViewModel
    {
        T? current = null;
        navigation.Navigated += viewModel =>
        {
            if (viewModel is T screen)
            {
                current = screen;
            }
        };

        navigation.NavigateTo<T>(parameter, saveHistory);

        return Assert.IsType<T>(current);
    }

    private static ServiceProvider BuildContainer()
    {
        var services = new ServiceCollection();
        services.AddScoped<ParameterScreen>();
        services.AddScoped<ResultScreen>();
        services.AddScoped<AsyncScreen>();
        services.AddScoped<FragmentService>();
        services.AddScoped<IFragmentService>(provider => provider.GetRequiredService<FragmentService>());
        return services.BuildServiceProvider();
    }

    private static NavigationService CreateNavigation(ServiceProvider container)
    {
        return new NavigationService(container.GetRequiredService<IServiceScopeFactory>());
    }

    public class ParameterScreen : ViewModel, INavigationAware
    {
        public object? Parameter { get; private set; }

        public object? Result { get; private set; }

        public int NavigatedFrom { get; private set; }

        public void OnNavigatedTo(object? parameter) => Parameter = parameter;

        public void OnNavigatedFrom() => NavigatedFrom++;

        public void OnNavigatedBack(object? result) => Result = result;
    }

    public sealed class ResultScreen : ViewModel
    {
    }

    public class AsyncScreen : ViewModel
    {
        public TaskCompletionSource? CreatedGate { get; set; }

        public TaskCompletionSource? DestroyedSignal { get; set; }

        public bool DestroyedWithCancelledToken { get; private set; }

        public override async Task OnCreatedAsync(CancellationToken cancellationToken)
        {
            if (CreatedGate is not null)
            {
                await CreatedGate.Task.WaitAsync(cancellationToken);
            }
        }

        public override Task OnDestroyAsync(CancellationToken cancellationToken)
        {
            DestroyedWithCancelledToken = cancellationToken.IsCancellationRequested;
            DestroyedSignal?.TrySetResult();
            return Task.CompletedTask;
        }
    }
}
