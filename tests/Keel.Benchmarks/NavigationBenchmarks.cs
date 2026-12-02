using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Benchmarks;

/// <summary>
/// Navigation that creates a scope and a screen for every move: the path a screen switch takes when the new
/// screen is not cached.
/// </summary>
[MemoryDiagnoser]
public class NavigationBenchmarks : IDisposable
{
    private const int Moves = 10_000;

    private ServiceProvider _provider = null!;
    private NavigationService _navigation = null!;

    [GlobalSetup]
    public void Setup()
    {
        var services = new ServiceCollection();
        services.AddScoped<BenchmarkRoot>();
        services.AddScoped<BenchmarkScreen>();
        _provider = services.BuildServiceProvider();
        _navigation = new NavigationService(_provider.GetRequiredService<IServiceScopeFactory>(), new ImmediateUiDispatcher());
        _navigation.NavigateTo<BenchmarkRoot>();
    }

    [GlobalCleanup]
    public void Cleanup() => Dispose();

    public void Dispose()
    {
        GC.SuppressFinalize(this);
        _navigation?.Dispose();
        _provider?.Dispose();
    }

    [Benchmark(OperationsPerInvoke = Moves)]
    public void NavigateAndBack()
    {
        for (var index = 0; index < Moves; index++)
        {
            _navigation.NavigateTo<BenchmarkScreen>(saveHistory: true);
            _navigation.Back();
        }
    }

    public sealed class BenchmarkRoot : ViewModel
    {
    }

    public sealed class BenchmarkScreen : ViewModel
    {
    }
}
