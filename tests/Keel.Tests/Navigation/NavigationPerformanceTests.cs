using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Xunit.Abstractions;

namespace Keel.Tests;

/// <summary>
/// End-to-end run of the navigation stack over the container an application builds:
/// <see cref="ServiceCollectionExtensions.AddKeel(IServiceCollection, IKeelRegistration, System.Reflection.Assembly[])"/>
/// composes the framework, a registration stands in for the generated one and names the screens and their views,
/// and a thousand stack moves run before the stack is shut down.
/// </summary>
/// <remarks>
/// The class runs inside the serialized collection because the wall clock is one of the assertions: a shared
/// runner under load would otherwise decide the result. The time budget is a coarse guard — it has to catch a
/// regression of an order of magnitude, so it is far above the observed time; the leak checks are exact.
/// </remarks>
[Collection(KeelRuntimeSharedState.Name)]
public sealed class NavigationPerformanceTests
{
    /// <summary>Stack moves per test: navigations, backs or cached navigations.</summary>
    private const int Moves = 1000;

    /// <summary>
    /// Upper bound for a thousand moves, each one followed by the render of the current screen. Five local runs
    /// took 18.2–19.1 ms for forward/back and 4.8–5.0 ms for the cached path, so the bound is about 26× the
    /// slowest of them: enough margin for a cold JIT and a loaded runner, and still tight enough to fail on a
    /// blow-up of that size (a history scan or a blocking wait per move). The counters of created and released
    /// screens, views and scopes are the exact budget for leaks; the clock only has to catch the coarse ones.
    /// </summary>
    private static readonly TimeSpan MovementBudget = TimeSpan.FromMilliseconds(500);

    private readonly ITestOutputHelper _output;

    public NavigationPerformanceTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public async Task ForwardAndBack_MovesAThousandTimes_ReleaseEveryScreenAndStayWithinBudget()
    {
        using var provider = Compose();
        Assert.IsType<ImmediateUiDispatcher>(provider.GetRequiredService<IUiDispatcher>());
        var navigation = provider.GetRequiredService<INavigationService>();
        var probe = provider.GetRequiredService<NavigationPerfProbe>();

        await navigation.NavigateToAsync<NavigationPerfScreenA>();
        RenderCurrent(navigation);

        var watch = Stopwatch.StartNew();

        for (var move = 0; move < Moves / 2; move++)
        {
            if (move % 2 == 0)
            {
                await navigation.NavigateToAsync<NavigationPerfScreenB>(saveHistory: true);
            }
            else
            {
                await navigation.NavigateToAsync<NavigationPerfScreenA>(saveHistory: true);
            }

            RenderCurrent(navigation);
        }

        for (var move = 0; move < Moves / 2; move++)
        {
            await navigation.BackAsync();
        }

        watch.Stop();

        // The root screen and one screen per forward move.
        Assert.Equal(1 + (Moves / 2), probe.ScreensCreated);
        Assert.Equal(1 + (Moves / 2), probe.ViewsCreated);
        Assert.False(navigation.CanGoBack);

        await navigation.ShutdownAsync();

        AssertReleased(navigation, probe);
        Report("forward/back", watch.Elapsed, Moves);
    }

    [Fact]
    public async Task Cached_MovesAThousandTimes_KeepsTwoScreensAndStaysWithinBudget()
    {
        using var provider = Compose();
        var navigation = provider.GetRequiredService<INavigationService>();
        var probe = provider.GetRequiredService<NavigationPerfProbe>();

        var watch = Stopwatch.StartNew();

        for (var move = 0; move < Moves; move++)
        {
            if (move % 2 == 0)
            {
                navigation.NavigateToCached<NavigationPerfScreenA>();
            }
            else
            {
                navigation.NavigateToCached<NavigationPerfScreenB>();
            }

            RenderCurrent(navigation);
        }

        watch.Stop();

        // The cache holds a screen per type: a thousand moves must not grow the live set beyond it.
        Assert.Equal(2, navigation.Cached.Count);
        Assert.Equal(2, probe.ScreensCreated);
        Assert.Equal(2, probe.ViewsCreated);
        Assert.Equal(2, probe.LiveScreens);

        await navigation.ShutdownAsync();

        AssertReleased(navigation, probe);
        Report("cached", watch.Elapsed, Moves);
    }

    private static void AssertReleased(INavigationService navigation, NavigationPerfProbe probe)
    {
        // Every screen that was created ran both parts of its destroy hook and had its scope disposed, so the
        // stack holds nothing after the shutdown, whatever path the screens took.
        Assert.Null(navigation.Current);
        Assert.Empty(navigation.Cached);
        // A screen always brings its scope and its view: without this the disposed counters could pass on zeros.
        Assert.Equal(probe.ScreensCreated, probe.ScopesCreated);
        Assert.Equal(probe.ScreensCreated, probe.ViewsCreated);
        Assert.Equal(probe.ScreensCreated, probe.ScreensDestroyed);
        Assert.Equal(probe.ScreensCreated, probe.ScreensDestroyedAsync);
        Assert.Equal(probe.ViewsCreated, probe.ViewsDisposed);
        Assert.Equal(probe.ScopesCreated, probe.ScopesDisposed);
        Assert.Equal(0, probe.LiveScreens);
    }

    private void Report(string kind, TimeSpan elapsed, int moves)
    {
        _output.WriteLine(
          "{0}: {1} moves in {2:0.###} ms ({3:0.###} ms per move), budget {4:0} ms",
          kind,
          moves,
          elapsed.TotalMilliseconds,
          elapsed.TotalMilliseconds / moves,
          MovementBudget.TotalMilliseconds);

        Assert.True(
          elapsed < MovementBudget,
          $"{kind}: {moves} moves took {elapsed.TotalMilliseconds:0.###} ms, budget {MovementBudget.TotalMilliseconds:0} ms.");
    }

    /// <summary>
    /// Builds the container the way an application does, then renders the screen the way a data template does:
    /// the pair comes from the view table and the view is resolved from the scope of the screen, so the scope
    /// owns it and disposing the scope is what releases it.
    /// </summary>
    private static void RenderCurrent(INavigationService navigation)
    {
        var screen = Assert.IsAssignableFrom<ViewModel>(navigation.Current);
        var table = screen.Services.GetRequiredService<IViewTable>();

        Assert.True(table.TryResolve(screen.GetType(), out var viewType));
        _ = screen.Services.GetRequiredService(viewType);
    }

    private static ServiceProvider Compose()
    {
        var services = new ServiceCollection();
        services.AddKeel(NavigationPerfRegistration.Instance);

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
    }

    /// <summary>
    /// Stands in for the registration the generator writes: the screens, their views and the view table.
    /// </summary>
    private sealed class NavigationPerfRegistration : IKeelRegistration
    {
        public static NavigationPerfRegistration Instance { get; } = new();

        public IReadOnlyList<Type> Register(IServiceCollection services)
        {
            services.AddSingleton<NavigationPerfProbe>();
            services.AddSingleton<IViewTable>(NavigationPerfViewTable.Instance);
            services.AddScoped<NavigationPerfScope>();
            services.AddScoped<NavigationPerfViewA>();
            services.AddScoped<NavigationPerfViewB>();
            services.AddScoped<NavigationPerfScreenA>();
            services.AddScoped<NavigationPerfScreenB>();

            return [typeof(NavigationPerfScreenA), typeof(NavigationPerfScreenB)];
        }
    }

    /// <summary>
    /// Table the generator writes from the <c>[View]</c> attributes: a comparison of types, no attribute lookup.
    /// </summary>
    private sealed class NavigationPerfViewTable : IViewTable
    {
        public static NavigationPerfViewTable Instance { get; } = new();

        public bool TryResolve(
          Type viewModelType,
          [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType)
        {
            switch (viewModelType)
            {
                case var type when type == typeof(NavigationPerfScreenA):
                    viewType = typeof(NavigationPerfViewA);

                    return true;
                case var type when type == typeof(NavigationPerfScreenB):
                    viewType = typeof(NavigationPerfViewB);

                    return true;
                default:
                    viewType = null!;

                    return false;
            }
        }
    }
}

/// <summary>
/// Counters of one end-to-end run. They are the exact part of the budget: a screen or a scope that outlives the
/// shutdown shows up as a difference here, whatever the wall clock says.
/// </summary>
public sealed class NavigationPerfProbe
{
    private int _screensCreated;
    private int _screensDestroyed;
    private int _screensDestroyedAsync;
    private int _viewsCreated;
    private int _viewsDisposed;
    private int _scopesCreated;
    private int _scopesDisposed;

    public int ScreensCreated => Volatile.Read(ref _screensCreated);

    public int ScreensDestroyed => Volatile.Read(ref _screensDestroyed);

    public int ScreensDestroyedAsync => Volatile.Read(ref _screensDestroyedAsync);

    public int ViewsCreated => Volatile.Read(ref _viewsCreated);

    public int ViewsDisposed => Volatile.Read(ref _viewsDisposed);

    public int ScopesCreated => Volatile.Read(ref _scopesCreated);

    public int ScopesDisposed => Volatile.Read(ref _scopesDisposed);

    /// <summary>Screens whose whole destroy, asynchronous part included, has finished.</summary>
    public int LiveScreens => ScreensCreated - ScreensDestroyedAsync;

    public void ScreenCreated() => Interlocked.Increment(ref _screensCreated);

    public void ScreenDestroyed() => Interlocked.Increment(ref _screensDestroyed);

    public void ScreenDestroyedAsync() => Interlocked.Increment(ref _screensDestroyedAsync);

    public void ViewCreated() => Interlocked.Increment(ref _viewsCreated);

    public void ViewDisposed() => Interlocked.Increment(ref _viewsDisposed);

    public void ScopeCreated() => Interlocked.Increment(ref _scopesCreated);

    public void ScopeDisposed() => Interlocked.Increment(ref _scopesDisposed);
}

/// <summary>
/// Screen of the end-to-end run: it counts its whole lifetime, and its asynchronous destroy hook runs, so the
/// shutdown has real wait to do.
/// </summary>
public abstract class NavigationPerfScreen : ViewModel
{
    private readonly NavigationPerfProbe _probe;

    protected NavigationPerfScreen(NavigationPerfProbe probe, NavigationPerfScope scope)
    {
        // The screen takes the scoped dependency so the container creates it in the scope of the screen.
        _ = scope;
        _probe = probe;
        probe.ScreenCreated();
    }

    public override void OnDestroy() => _probe.ScreenDestroyed();

    public override async Task OnDestroyAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        await Task.Yield();

        _probe.ScreenDestroyedAsync();
    }
}

public sealed class NavigationPerfScreenA : NavigationPerfScreen
{
    public NavigationPerfScreenA(NavigationPerfProbe probe, NavigationPerfScope scope)
      : base(probe, scope)
    {
    }
}

public sealed class NavigationPerfScreenB : NavigationPerfScreen
{
    public NavigationPerfScreenB(NavigationPerfProbe probe, NavigationPerfScope scope)
      : base(probe, scope)
    {
    }
}

/// <summary>
/// Scoped dependency of a screen: it exists to prove that the scope of the screen is disposed with it.
/// </summary>
public sealed class NavigationPerfScope : IDisposable
{
    private readonly NavigationPerfProbe _probe;

    public NavigationPerfScope(NavigationPerfProbe probe)
    {
        _probe = probe;
        probe.ScopeCreated();
    }

    public void Dispose()
    {
        _probe.ScopeDisposed();
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// View of the end-to-end run: created from the scope of its screen, so the scope is what disposes it.
/// </summary>
public abstract class NavigationPerfView : IDisposable
{
    private readonly NavigationPerfProbe _probe;

    protected NavigationPerfView(NavigationPerfProbe probe)
    {
        _probe = probe;
        probe.ViewCreated();
    }

    public void Dispose()
    {
        _probe.ViewDisposed();
        GC.SuppressFinalize(this);
    }
}

public sealed class NavigationPerfViewA : NavigationPerfView
{
    public NavigationPerfViewA(NavigationPerfProbe probe)
      : base(probe)
    {
    }
}

public sealed class NavigationPerfViewB : NavigationPerfView
{
    public NavigationPerfViewB(NavigationPerfProbe probe)
      : base(probe)
    {
    }
}
