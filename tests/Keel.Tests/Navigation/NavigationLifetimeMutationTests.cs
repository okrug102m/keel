using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// The exit paths of <see cref="NavigationLifetime"/> itself: every one of them must cancel the lifetime
/// token, dispose the nested scopes and the scope of the screen, release the ownership and run the pause
/// hook — whether the destroy hooks succeed, fail or never ran. Existing navigation tests see the effects
/// through a whole stack; these tests look at the lifetime methods one at a time, so a dropped statement
/// in a <c>finally</c> block cannot hide behind the behavior of the caller.
/// </summary>
[Collection(KeelRuntimeSharedState.Name)]
public class NavigationLifetimeMutationTests
{
    [Fact]
    public async Task ReleaseElement_RunsTheWholeTeardown_OnTheSuccessPath()
    {
        using var provider = BuildContainer(out var tracker);
        var (element, screen) = CreateElement<ProbeScreen>(provider);
        var owner = ClaimOwnership(screen);

        await NavigationLifetime.ReleaseElementAsync(element);

        Assert.Equal(1, screen.Paused);
        Assert.Equal(1, screen.Destroyed);
        Assert.Equal(1, tracker.Disposed);
        AssertLifetimeReleased(element, screen, owner);
    }

    [Fact]
    public async Task ReleaseElement_RunsTheWholeTeardown_WhenTheDestroyHookFails()
    {
        using var provider = BuildContainer(out var tracker);
        var (element, screen) = CreateElement<ProbeScreen>(provider);
        var owner = ClaimOwnership(screen);
        screen.DestroyFailure = new InvalidOperationException("The destroy hook failed.");

        var failure = await Record.ExceptionAsync(() => NavigationLifetime.ReleaseElementAsync(element));

        Assert.Same(screen.DestroyFailure, failure);
        Assert.Equal(1, tracker.Disposed);
        AssertLifetimeReleased(element, screen, owner);
    }

    [Fact]
    public async Task DestroyElement_SwallowsTheHookFailure_ButRunsTheWholeTeardown()
    {
        using var provider = BuildContainer(out var tracker);
        var (element, screen) = CreateElement<ProbeScreen>(provider);
        var owner = ClaimOwnership(screen);
        screen.DestroyFailure = new InvalidOperationException("The destroy hook failed.");

        // The navigation exception belongs to the caller of the mover: a cleanup failure must not replace it.
        var failure = await Record.ExceptionAsync(() => NavigationLifetime.DestroyElementAsync(element));

        Assert.Null(failure);
        Assert.Equal(1, screen.Paused);
        Assert.Equal(1, tracker.Disposed);
        AssertLifetimeReleased(element, screen, owner);
    }

    [Fact]
    public async Task DestroyElement_PausesTheScreen()
    {
        using var provider = BuildContainer(out var tracker);
        var (element, screen) = CreateElement<ProbeScreen>(provider);
        var owner = ClaimOwnership(screen);

        await NavigationLifetime.DestroyElementAsync(element);

        // A removed statement leaves the screen unpaused: the hook is part of the teardown, not an extra.
        Assert.Equal(1, screen.Paused);
        AssertLifetimeReleased(element, screen, owner);
    }

    [Fact]
    public async Task ShutdownElement_PausesTheScreen_AndRunsTheWholeTeardown()
    {
        using var provider = BuildContainer(out var tracker);
        var (element, screen) = CreateElement<ProbeScreen>(provider);
        var owner = ClaimOwnership(screen);

        await NavigationLifetime.ShutdownElementAsync(element);

        Assert.Equal(1, screen.Paused);
        Assert.Equal(1, screen.Destroyed);
        Assert.Equal(1, tracker.Disposed);
        AssertLifetimeReleased(element, screen, owner);
    }

    [Fact]
    public async Task ShutdownElement_ReportsTheHookFailure_AndStillReleases()
    {
        var reported = new List<Exception>();
        using var runtime = RuntimeScope.With(unhandledError: reported.Add);

        using var provider = BuildContainer(out var tracker);
        var (element, screen) = CreateElement<ProbeScreen>(provider);
        var owner = ClaimOwnership(screen);
        screen.DestroyFailure = new InvalidOperationException("The destroy hook failed.");

        var failure = await Record.ExceptionAsync(() => NavigationLifetime.ShutdownElementAsync(element));

        // A broken screen does not stop the shutdown and does not stay silent either.
        Assert.Null(failure);
        var report = Assert.Single(reported);
        Assert.Same(screen.DestroyFailure, report);
        Assert.Equal(1, tracker.Disposed);
        AssertLifetimeReleased(element, screen, owner);
    }

    [Fact]
    public async Task DestroyCached_PausesTheScreen_AndRunsTheWholeTeardown()
    {
        using var provider = BuildContainer(out var tracker);
        var (element, screen) = CreateElement<ProbeScreen>(provider);
        var owner = ClaimOwnership(screen);

        await NavigationLifetime.DestroyCachedAsync(element);

        Assert.Equal(1, screen.Paused);
        Assert.Equal(1, screen.Destroyed);
        Assert.Equal(1, tracker.Disposed);
        AssertLifetimeReleased(element, screen, owner);
    }

    [Fact]
    public async Task DestroyCached_WhenTheDestroyHookFails_StillReleasesTheScreen()
    {
        using var provider = BuildContainer(out var tracker);
        var (element, screen) = CreateElement<ProbeScreen>(provider);
        var owner = ClaimOwnership(screen);
        screen.DestroyFailure = new InvalidOperationException("The destroy hook failed.");

        var failure = await Record.ExceptionAsync(() => NavigationLifetime.DestroyCachedAsync(element));

        Assert.Same(screen.DestroyFailure, failure);
        Assert.Equal(1, tracker.Disposed);
        AssertLifetimeReleased(element, screen, owner);
    }

    [Fact]
    public async Task ReleaseElement_DisposesTheNestedScopes()
    {
        using var provider = BuildContainer(out _);
        var (element, screen) = CreateElement<ProbeScreen>(provider);
        var owner = ClaimOwnership(screen);
        var nested = new NavigationService(provider.GetRequiredService<IServiceScopeFactory>(), new ImmediateUiDispatcher());
        element.AddScope(nested);

        await NavigationLifetime.ReleaseElementAsync(element);

        // DisposeScopes is part of every exit path: a nested stack has no life of its own afterwards.
        Assert.Throws<ObjectDisposedException>(() => nested.NavigateTo<TestScreen>());
    }

    [Fact]
    public async Task DestroyCached_DisposesTheNestedScopes()
    {
        using var provider = BuildContainer(out _);
        var (element, screen) = CreateElement<ProbeScreen>(provider);
        var owner = ClaimOwnership(screen);
        var nested = new NavigationService(provider.GetRequiredService<IServiceScopeFactory>(), new ImmediateUiDispatcher());
        element.AddScope(nested);

        await NavigationLifetime.DestroyCachedAsync(element);

        Assert.Throws<ObjectDisposedException>(() => nested.NavigateTo<TestScreen>());
    }

    [Fact]
    public void Start_WhenTheTaskIsCompleteAndFaulted_ThrowsSynchronously()
    {
        var failure = new InvalidOperationException("The hook failed.");
        var task = Task.FromException(failure);

        var thrown = Assert.Throws<InvalidOperationException>(() => NavigationLifetime.Start(task));

        // A finished task keeps the old behaviour: its exception reaches the caller, not the error sink.
        Assert.Same(failure, thrown);
    }

    [Fact]
    public async Task Start_WhenTheTaskIsStillRunning_DoesNotBlockTheCaller()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var start = Task.Run(() => NavigationLifetime.Start(gate.Task));

        // The negated completion check would block the calling thread on GetResult(): it must return instead.
        var finished = await Task.WhenAny(start, Task.Delay(TimeSpan.FromSeconds(5)));

        Assert.True(
          finished == start,
          "Start blocked on a running task: the caller thread must be released.");
        await start;

        gate.TrySetResult();
    }

    [Fact]
    public async Task Start_WhenTheRunningTaskFailsLater_ReportsToTheErrorSink()
    {
        var reported = new List<Exception>();
        using var runtime = RuntimeScope.With(unhandledError: reported.Add);
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        NavigationLifetime.Start(gate.Task);
        gate.SetException(new InvalidOperationException("The hook failed."));

        // FireAndForget is what keeps the failure observable: removing it loses the report entirely.
        for (var attempt = 0; attempt < 100 && reported.Count == 0; attempt++)
        {
            await Task.Delay(20);
        }

        var report = Assert.Single(reported);
        Assert.IsType<InvalidOperationException>(report);
    }

    [Fact]
    public async Task ReleaseElement_ContinuesOnTheCapturedSynchronizationContext()
    {
        await AssertContextCapture(element => NavigationLifetime.ReleaseElementAsync(element));
    }

    [Fact]
    public async Task DestroyElement_ContinuesOnTheCapturedSynchronizationContext()
    {
        await AssertContextCapture(element => NavigationLifetime.DestroyElementAsync(element));
    }

    [Fact]
    public async Task ShutdownElement_ContinuesOnTheCapturedSynchronizationContext()
    {
        await AssertContextCapture(element => NavigationLifetime.ShutdownElementAsync(element));
    }

    [Fact]
    public async Task DestroyCached_ContinuesOnTheCapturedSynchronizationContext()
    {
        await AssertContextCapture(element => NavigationLifetime.DestroyCachedAsync(element));
    }

    /// <summary>
    /// Runs one lifetime method with a synchronization context installed and the destroy hook suspended. Every
    /// continuation of the chain must come back to the context, so draining it one callback at a time finishes
    /// the release; a continuation that escapes to the thread pool leaves the task unfinished with an empty
    /// queue.
    /// </summary>
    private static async Task AssertContextCapture(Func<NavigationElement, Task> lifetime)
    {
        using var provider = BuildContainer(out _);
        var (element, screen) = CreateElement<GatedDestroyScreen>(provider);
        var owner = ClaimOwnership(screen);
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        ((GatedDestroyScreen)screen).DestroyGate = gate.Task;

        var context = new PumpingSynchronizationContext();
        var previous = SynchronizationContext.Current;
        Task operation;
        SynchronizationContext.SetSynchronizationContext(context);
        try
        {
            operation = lifetime(element);
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }

        gate.TrySetResult();

        var drained = 0;
        while (!operation.IsCompleted && context.Pending > 0 && drained < 100)
        {
            context.RunOne();
            drained++;
        }

        Assert.True(
          operation.IsCompleted,
          "The teardown did not finish by draining the captured context: a continuation escaped it.");

        await operation.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(1, screen.Destroyed);
        Assert.True(ScreenOwnership.TryClaim(screen, new object()), "The screen ownership was not released.");
        ScreenOwnership.Release(screen);
    }

    private static void AssertLifetimeReleased(NavigationElement element, ProbeScreen screen, object owner)
    {
        _ = owner;

        // CancelLifetime disposes the token source: a surviving token means the statement never ran.
        Assert.True(screen.LifetimeToken.IsCancellationRequested, "The lifetime token was never cancelled.");
        Assert.Throws<ObjectDisposedException>(() => element.LifetimeToken.WaitHandle);

        // Release returns the screen to the pool of claimable screens: a different owner must be able to
        // take it, which is exactly what a stack shows when the screen enters one again.
        Assert.True(
          ScreenOwnership.TryClaim(screen, new object()),
          "The screen ownership was not released: the screen can never enter a stack again.");
        ScreenOwnership.Release(screen);
    }

    private static object ClaimOwnership(ProbeScreen screen)
    {
        var owner = new object();
        Assert.True(ScreenOwnership.TryClaim(screen, owner), "The test could not claim the screen.");

        return owner;
    }

    private static (NavigationElement Element, ProbeScreen Screen) CreateElement<T>(ServiceProvider provider)
      where T : ProbeScreen
    {
        var scope = provider.GetRequiredService<IServiceScopeFactory>().CreateScope();
        var element = NavigationElement.Create(scope, typeof(T), parameter: null, cached: false);

        return (element, (ProbeScreen)element.ViewModel);
    }

    private static ServiceProvider BuildContainer(out LifetimeProbeTracker tracker)
    {
        tracker = new LifetimeProbeTracker();

        var services = new ServiceCollection();
        services.AddSingleton(tracker);
        services.AddScoped<LifetimeScopeProbe>();
        services.AddScoped<ProbeScreen>();
        services.AddScoped<GatedDestroyScreen>();
        services.AddScoped<TestScreen>();
        services.AddScoped<FragmentService>();
        services.AddScoped<IFragmentService>(provider => provider.GetRequiredService<FragmentService>());

        return services.BuildServiceProvider();
    }

    /// <summary>Counts the disposals of the scoped probe: one per screen scope the container released.</summary>
    public sealed class LifetimeProbeTracker
    {
        private int _disposed;

        public int Disposed => Volatile.Read(ref _disposed);

        public void Increment() => Interlocked.Increment(ref _disposed);
    }

    /// <summary>
    /// Scoped dependency of the probe screens: the scope of the screen is what has to dispose it, so the
    /// counter is the observable proof of <c>element.Scope.Dispose()</c>.
    /// </summary>
    public sealed class LifetimeScopeProbe : IDisposable
    {
        private readonly LifetimeProbeTracker _tracker;

        public LifetimeScopeProbe(LifetimeProbeTracker tracker) => _tracker = tracker;

        public void Dispose()
        {
            _tracker.Increment();
            GC.SuppressFinalize(this);
        }
    }

    /// <summary>
    /// Screen that records the hooks and can be told to fail its destroy hook: the teardown of the element
    /// must run whatever the hook does.
    /// </summary>
    public class ProbeScreen : ViewModel
    {
        public ProbeScreen(LifetimeScopeProbe probe) => _ = probe;

        public int Paused { get; private set; }

        public int Destroyed { get; private set; }

        public Exception? DestroyFailure { get; set; }

        public override void OnPause() => Paused++;

        public override void OnDestroy()
        {
            Destroyed++;
            base.OnDestroy();
        }

        public override Task OnDestroyAsync(CancellationToken cancellationToken)
        {
            if (DestroyFailure is not null)
            {
                throw DestroyFailure;
            }

            return Task.CompletedTask;
        }
    }

    /// <summary>Screen whose asynchronous destroy hook waits for the test to release it.</summary>
    public sealed class GatedDestroyScreen : ProbeScreen
    {
        public GatedDestroyScreen(LifetimeScopeProbe probe)
          : base(probe)
        {
        }

        public Task DestroyGate { get; set; } = Task.CompletedTask;

        public override async Task OnDestroyAsync(CancellationToken cancellationToken)
        {
            _ = cancellationToken;
            await DestroyGate.ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Context that never runs a callback on its own: the test drains it one at a time, which is what makes
    /// a continuation that escaped to the thread pool visible — the queue empties while the task is unfinished.
    /// </summary>
    private sealed class PumpingSynchronizationContext : SynchronizationContext
    {
        private readonly Queue<(SendOrPostCallback Callback, object? State)> _queue = new();

        public int Pending
        {
            get
            {
                lock (_queue)
                {
                    return _queue.Count;
                }
            }
        }

        public override void Post(SendOrPostCallback d, object? state)
        {
            lock (_queue)
            {
                _queue.Enqueue((d, state));
            }
        }

        public void RunOne()
        {
            (SendOrPostCallback Callback, object? State) item;
            lock (_queue)
            {
                item = _queue.Dequeue();
            }

            item.Callback(item.State);
        }
    }
}
