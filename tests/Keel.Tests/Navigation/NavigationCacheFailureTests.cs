using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// A cached screen that failed to open must leave the cache: keeping it would hand the same half-created
/// instance and its live scope to the next navigation, and nothing would ever destroy it.
/// </summary>
public class NavigationCacheFailureTests
{
    [Fact]
    public void NavigateToCached_FailingOnCreated_RemovesTheScreenAndReleasesItsScope()
    {
        var probe = new CachedCreationProbe();
        using var container = BuildContainer(probe);
        var navigation = CreateNavigation(container);

        Assert.Throws<InvalidOperationException>(() => navigation.NavigateToCached<FailingCachedScreen>());

        Assert.Empty(navigation.Cached);
        Assert.Null(navigation.Current);
        Assert.False(navigation.CanGoBack);

        var failed = Assert.Single(probe.Created);

        Assert.Equal(1, failed.Created);
        Assert.Equal(1, failed.Destroyed);
        Assert.True(failed.ScopeProbe.Disposed);
    }

    [Fact]
    public void NavigateToCached_AfterAFailedOpen_CreatesTheScreenAgain()
    {
        var probe = new CachedCreationProbe();
        using var container = BuildContainer(probe);
        var navigation = CreateNavigation(container);

        Assert.Throws<InvalidOperationException>(() => navigation.NavigateToCached<FailingCachedScreen>());

        probe.Fail = false;

        navigation.NavigateToCached<FailingCachedScreen>();

        Assert.Equal(2, probe.Created.Count);
        Assert.Same(probe.Created[1], navigation.Current);
        Assert.Same(navigation.Current, Assert.Single(navigation.Cached));
        Assert.Equal(1, probe.Created[1].Created);
        Assert.Equal(0, probe.Created[1].Destroyed);
    }

    [Fact]
    public async Task NavigateToCached_FailingAfterSuspending_StillLeavesTheCache()
    {
        var probe = new CachedCreationProbe { Suspend = true };
        using var container = BuildContainer(probe);
        var navigation = CreateNavigation(container);

        // The hook is still suspended when the synchronous call returns, so the failure really belongs to the
        // asynchronous path: the caller sees no exception and the screen has to leave the cache on its own.
        navigation.NavigateToCached<FailingCachedScreen>();

        probe.Release.SetResult();

        await probe.Destroyed.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Empty(navigation.Cached);
        Assert.Null(navigation.Current);
        Assert.False(navigation.CanGoBack);

        var failed = Assert.Single(probe.Created);

        Assert.Equal(1, failed.Created);
        Assert.Equal(1, failed.Destroyed);
    }

    private static ServiceProvider BuildContainer(CachedCreationProbe probe)
    {
        var services = new ServiceCollection();
        services.AddSingleton(probe);
        services.AddScoped<ScopeProbe>();
        services.AddScoped<FailingCachedScreen>();
        services.AddScoped<FragmentService>();
        services.AddScoped<IFragmentService>(provider => provider.GetRequiredService<FragmentService>());

        return services.BuildServiceProvider();
    }

    private static NavigationService CreateNavigation(ServiceProvider container)
    {
        return new NavigationService(container.GetRequiredService<IServiceScopeFactory>(), new ImmediateUiDispatcher());
    }
}

public sealed class CachedCreationProbe
{
    public bool Fail { get; set; } = true;

    public bool Suspend { get; set; }

    /// <summary>
    /// Lets a suspended creation hook go on. A <see cref="Task.Yield"/> is not enough here: the continuation
    /// may run before the synchronous navigation call has returned, and then the failure is a synchronous one.
    /// </summary>
    public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource Destroyed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public List<FailingCachedScreen> Created { get; } = [];
}

public sealed class ScopeProbe : IDisposable
{
    public bool Disposed { get; private set; }

    public void Dispose() => Disposed = true;
}

public sealed class FailingCachedScreen : TestScreen
{
    private readonly CachedCreationProbe _probe;

    public FailingCachedScreen(CachedCreationProbe probe, ScopeProbe scopeProbe)
    {
        _probe = probe;
        ScopeProbe = scopeProbe;
        probe.Created.Add(this);
    }

    public ScopeProbe ScopeProbe { get; }

    public override async Task OnCreatedAsync(CancellationToken cancellationToken)
    {
        if (_probe.Suspend)
        {
            await _probe.Release.Task.ConfigureAwait(false);
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (_probe.Fail)
        {
            throw new InvalidOperationException("The cached screen failed to open.");
        }
    }

    public override void OnDestroy()
    {
        base.OnDestroy();
        _probe.Destroyed.TrySetResult();
    }
}
