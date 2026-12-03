using Keel.Abstractions.Modules;
using Keel.Abstractions.Navigation;
using Keel.Extensions.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests.Navigation;

public class ScreenFilterTests
{
    [Fact]
    public async Task FiltersRunGloballyThenByGroup()
    {
        var trace = new FilterTrace();
        using var provider = Provider(trace);
        var navigation = provider.GetRequiredService<INavigationService>();

        Assert.True(await navigation.NavigateToAsync("orders"));

        Assert.Equal(["global", "orders", "screen"], trace.Steps);
        Assert.IsType<FilteredScreen>(navigation.Current);
    }

    [Fact]
    public async Task AFilterThatDoesNotCallNext_DoesNotOpenTheScreen()
    {
        var trace = new FilterTrace();
        using var provider = Provider(trace, shortCircuit: true);
        var navigation = provider.GetRequiredService<INavigationService>();

        Assert.False(await navigation.NavigateToAsync("orders"));

        Assert.Null(navigation.Current);
        Assert.Equal(["global"], trace.Steps);
    }

    [Fact]
    public async Task AThrowingFilter_LeavesTheStackAndTheCurrentScreenUnchanged()
    {
        var trace = new FilterTrace();
        using var provider = Provider(trace, throwing: true);
        var navigation = provider.GetRequiredService<INavigationService>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => navigation.NavigateToAsync("orders"));

        Assert.Null(navigation.Current);
    }

    private static ServiceProvider Provider(FilterTrace trace, bool shortCircuit = false, bool throwing = false)
    {
        var services = new ServiceCollection();
        services.AddSingleton(trace);
        services.AddSingleton(new FilterOptions(shortCircuit, throwing));
        services.AddKeelModule<FilterModule>();
        services.AddSingleton<IRouteTable>(new TestRoutes());
        return services.BuildServiceProvider();
    }

    private sealed class TestRoutes : IRouteTable
    {
        public bool TryResolve(string route, out Type viewModelType)
        {
            if (route == "orders")
            {
                viewModelType = typeof(FilteredScreen);

                return true;
            }

            viewModelType = null!;

            return false;
        }
    }
}

public sealed record FilterOptions(bool ShortCircuit, bool Throwing);

public sealed class FilterTrace
{
    public List<string> Steps { get; } = [];
}

public sealed class GlobalFilter(FilterTrace trace, FilterOptions options) : IScreenFilter
{
    public Task InvokeAsync(ScreenContext context, ScreenNext continuation)
    {
        trace.Steps.Add("global");

        return options.ShortCircuit ? Task.CompletedTask : continuation();
    }
}

public sealed class GroupFilter(FilterTrace trace, FilterOptions options) : IScreenFilter
{
    public Task InvokeAsync(ScreenContext context, ScreenNext continuation)
    {
        trace.Steps.Add("orders");

        if (options.Throwing)
        {
            throw new InvalidOperationException("filter");
        }

        return continuation();
    }
}

public sealed class ScreenFilter(FilterTrace trace) : IScreenFilter
{
    public Task InvokeAsync(ScreenContext context, ScreenNext continuation)
    {
        trace.Steps.Add("screen");

        return continuation();
    }
}

public sealed class FilteredScreen : ViewModel;

[KeelModule("filters")]
public sealed class FilterModule : IKeelModule
{
    public void Configure(IKeelModuleBuilder builder)
    {
        builder.UseFilter<GlobalFilter>();
        builder.MapGroup("orders", group =>
        {
            group.Screen<FilteredScreen>();
            group.UseFilter<GroupFilter>();
        });
        builder.UseFilter<ScreenFilter>();
    }
}
