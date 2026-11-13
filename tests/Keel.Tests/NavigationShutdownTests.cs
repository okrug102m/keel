using Keel.Abstractions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// Shutting a navigation stack down after its container is gone must not throw: the screens still have to be
/// paused and destroyed, and no failure may reach the application receiver.
/// </summary>
[Collection("KeelRuntime")]
public class NavigationShutdownTests
{
    [Fact]
    public void Dispose_AfterTheContainerIsDisposed_ReportsNothing()
    {
        var reported = 0;
        using var scope = RuntimeScope.With(unhandledError: _ => Interlocked.Increment(ref reported));

        var services = new ServiceCollection();
        services.AddScoped<TestScreen>();
        services.AddScoped<FragmentService>();
        services.AddScoped<IFragmentService>(provider => provider.GetRequiredService<FragmentService>());

        var container = services.BuildServiceProvider();
        var navigation = new NavigationService(container.GetRequiredService<IServiceScopeFactory>());
        navigation.NavigateTo<TestScreen>();

        // Контейнер уходит первым: экран ещё должен пережить паузу и уничтожение без исключения.
        container.Dispose();
        navigation.Dispose();

        Assert.Equal(0, reported);
    }
}
