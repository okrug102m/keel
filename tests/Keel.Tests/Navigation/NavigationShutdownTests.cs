using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// Shutting a navigation stack down after its container is gone must not throw: the screens still have to be
/// paused and destroyed, and no failure may reach the application receiver. Freeing a screen is always the
/// work of the thread that owns its UI objects, whatever thread asked for it.
/// </summary>
[Collection(KeelRuntimeSharedState.Name)]
public class NavigationShutdownTests
{
    private static ServiceProvider BuildContainer(IUiDispatcher? dispatcher = null)
    {
        var services = new ServiceCollection();
        services.AddScoped<TestScreen>();
        services.AddScoped<OtherScreen>();
        services.AddScoped<FragmentService>();
        services.AddScoped<IFragmentService>(provider => provider.GetRequiredService<FragmentService>());
        services.AddSingleton<NavigationService>();

        services.AddSingleton<IUiDispatcher>(dispatcher ?? new ImmediateUiDispatcher());

        return services.BuildServiceProvider();
    }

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
        var navigation = new NavigationService(container.GetRequiredService<IServiceScopeFactory>(), new ImmediateUiDispatcher());
        navigation.NavigateTo<TestScreen>();

        // The container goes first: the screen still has to survive a pause and a destroy without throwing.
        container.Dispose();
        navigation.Dispose();

        Assert.Equal(0, reported);
    }

    [Fact]
    public async Task Dispose_FromBackground_RunsTheShutdownOnTheUiDispatcher()
    {
        var dispatcher = new RecordingUiDispatcher();

        using var container = BuildContainer(dispatcher);
        var navigation = container.GetRequiredService<NavigationService>();
        navigation.NavigateTo<TestScreen>();
        var screen = Assert.IsType<TestScreen>(navigation.Current);

        await Task.Run(navigation.Dispose);

        // The background caller must not run the screen lifetime itself: the UI thread owns the scope.
        Assert.Equal(0, screen.Destroyed);
        Assert.True(dispatcher.Posted > 0);

        dispatcher.RunPending();

        Assert.Equal(1, screen.Destroyed);
    }

    [Fact]
    public void Dispose_Twice_ReleasesTheScreensOnce()
    {
        using var container = BuildContainer();
        var navigation = container.GetRequiredService<NavigationService>();
        navigation.NavigateTo<TestScreen>();
        var screen = Assert.IsType<TestScreen>(navigation.Current);

        navigation.Dispose();
        var second = Record.Exception(navigation.Dispose);

        Assert.Null(second);
        Assert.Equal(1, screen.Destroyed);
    }

    [Fact]
    public void NavigateTo_AfterDispose_DoesNotRestoreTheStack()
    {
        using var container = BuildContainer();
        var navigation = container.GetRequiredService<NavigationService>();
        navigation.NavigateTo<TestScreen>();
        var screen = Assert.IsType<TestScreen>(navigation.Current);

        navigation.Dispose();

        Assert.Throws<ObjectDisposedException>(() => navigation.NavigateTo<TestScreen>());
        Assert.Throws<ObjectDisposedException>(() => navigation.NavigateToCached<TestScreen>());
        Assert.Null(navigation.Current);
        Assert.False(navigation.CanGoBack);
        Assert.Empty(navigation.Cached);
        Assert.Equal(1, screen.Destroyed);
    }

    [Fact]
    public async Task Back_FromBackground_ReleasesTheScreenOnTheUiDispatcher()
    {
        var dispatcher = new RecordingUiDispatcher();

        using var container = BuildContainer(dispatcher);
        var navigation = container.GetRequiredService<NavigationService>();
        navigation.NavigateTo<TestScreen>();
        var previous = Assert.IsType<TestScreen>(navigation.Current);
        navigation.NavigateTo<OtherScreen>(saveHistory: true);
        var top = Assert.IsType<OtherScreen>(navigation.Current);

        await Task.Run(navigation.Back);

        // The screen below is resumed by the UI thread as well: the background caller only queues the work.
        Assert.Equal(0, top.Destroyed);
        Assert.Equal(0, previous.Resumed);
        Assert.True(dispatcher.Posted > 0);

        dispatcher.RunPending();

        Assert.Same(previous, navigation.Current);
        Assert.Equal(1, top.Destroyed);
        Assert.Equal(1, previous.Resumed);
    }

    [Fact]
    public async Task RemoveCached_FromBackground_ReleasesTheScreenOnTheUiDispatcher()
    {
        var dispatcher = new RecordingUiDispatcher();

        using var container = BuildContainer(dispatcher);
        var navigation = container.GetRequiredService<NavigationService>();
        navigation.NavigateToCached<TestScreen>();
        var screen = Assert.IsType<TestScreen>(navigation.Current);

        var removed = await Task.Run(navigation.RemoveCached<TestScreen>);

        Assert.True(removed);
        Assert.Equal(0, screen.Destroyed);
        Assert.True(dispatcher.Posted > 0);

        dispatcher.RunPending();

        Assert.Equal(1, screen.Destroyed);
    }

    [Fact]
    public async Task ClearCache_FromBackground_ReleasesTheScreensOnTheUiDispatcher()
    {
        var dispatcher = new RecordingUiDispatcher();

        using var container = BuildContainer(dispatcher);
        var navigation = container.GetRequiredService<NavigationService>();
        navigation.NavigateToCached<TestScreen>();
        navigation.NavigateToCached<OtherScreen>();
        var screen = Assert.IsType<OtherScreen>(navigation.Current);

        await Task.Run(navigation.ClearCache);

        Assert.Equal(0, screen.Destroyed);
        Assert.True(dispatcher.Posted > 0);

        dispatcher.RunPending();

        Assert.Equal(1, screen.Destroyed);
    }

    [Fact]
    public async Task ShutdownAsync_WaitsForTheReleaseOnTheUiDispatcher()
    {
        var dispatcher = new RecordingUiDispatcher();

        using var container = BuildContainer(dispatcher);
        var navigation = container.GetRequiredService<NavigationService>();
        navigation.NavigateTo<TestScreen>();
        var screen = Assert.IsType<TestScreen>(navigation.Current);

        var shutdown = navigation.ShutdownAsync();

        Assert.Equal(0, screen.Destroyed);

        dispatcher.RunPending();
        await shutdown;

        Assert.Equal(1, screen.Destroyed);
    }

    [Fact]
    public async Task ShutdownAsync_WaitsForTheAsynchronousDestroyHooks_AndTheScopeDisposal()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tracker = new ScopedProbeTracker();

        var services = new ServiceCollection();
        services.AddSingleton(release);
        services.AddSingleton(tracker);
        services.AddScoped<ScopedProbe>();
        services.AddScoped<AsyncDestroyScreen>();
        services.AddScoped<FragmentService>();
        services.AddScoped<IFragmentService>(provider => provider.GetRequiredService<FragmentService>());

        using var container = services.BuildServiceProvider();
        var navigation = new NavigationService(container.GetRequiredService<IServiceScopeFactory>(), new ImmediateUiDispatcher());
        navigation.NavigateTo<AsyncDestroyScreen>();
        var screen = Assert.IsType<AsyncDestroyScreen>(navigation.Current);

        var shutdown = navigation.ShutdownAsync();

        try
        {
            // The asynchronous destroy hook and the scope disposal are part of the shutdown: a caller that
            // awaits it must not see a finished task while they are still running.
            Assert.False(shutdown.IsCompleted);
            Assert.False(screen.DestroyHookFinished);
            Assert.Equal(0, tracker.Disposed);
        }
        finally
        {
            release.TrySetResult();
        }

        await shutdown.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.True(screen.DestroyHookFinished);
        Assert.Equal(1, tracker.Disposed);
    }

    [Fact]
    public async Task ShutdownAsync_WhenTheDispatcherAcceptsButNeverRuns_CompletesAndReports()
    {
        var time = new ManualTimeProvider();
        var errors = new List<Exception>();
        var tracker = new ScopedProbeTracker();
        using var runtime = RuntimeScope.With(timeProvider: time, unhandledError: errors.Add);

        var dispatcher = new LostDispatcher();

        var services = new ServiceCollection();
        services.AddSingleton(tracker);
        services.AddScoped<ScopedProbe>();
        services.AddScoped<ProbeShutdownScreen>();
        services.AddScoped<FragmentService>();
        services.AddScoped<IFragmentService>(provider => provider.GetRequiredService<FragmentService>());
        services.AddSingleton<NavigationService>();
        services.AddSingleton<IUiDispatcher>(dispatcher);

        using var container = services.BuildServiceProvider();
        var navigation = container.GetRequiredService<NavigationService>();
        navigation.NavigateTo<ProbeShutdownScreen>();
        var screen = Assert.IsType<ProbeShutdownScreen>(navigation.Current);

        var shutdown = navigation.ShutdownAsync();

        Assert.False(shutdown.IsCompleted);
        Assert.Equal(0, screen.Destroyed);

        time.Advance(TimeSpan.FromSeconds(5));

        await shutdown.WaitAsync(TimeSpan.FromSeconds(2));

        // The caller does not own the screens: the accepted-but-lost release must not run either hook.
        Assert.Equal(0, screen.Destroyed);
        Assert.Null(screen.DestroyThreadId);
        Assert.Equal(1, tracker.Disposed);
        Assert.Null(navigation.Current);
        var report = Assert.Single(errors);
        var timeout = Assert.IsType<TimeoutException>(report);
        Assert.Contains("dispatcher did not run", timeout.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ShutdownTimeout_DoesNotReportToAHandlerInstalledAfterTheRuntimeScope()
    {
        var time = new ManualTimeProvider();
        var errors = new List<Exception>();
        var dispatcher = new LostDispatcher();

        using (var runtime = RuntimeScope.With(timeProvider: time, unhandledError: errors.Add))
        {
            using var container = BuildContainer(dispatcher);
            var navigation = container.GetRequiredService<NavigationService>();
            navigation.NavigateTo<TestScreen>();

            var shutdown = navigation.ShutdownAsync();
            time.Advance(TimeSpan.FromSeconds(5));
            await shutdown.WaitAsync(TimeSpan.FromSeconds(2));
        }

        Assert.Single(errors);

        var late = new List<Exception>();
        using var next = RuntimeScope.With(unhandledError: late.Add);

        // The queued release may still be executed by a live dispatcher later; it must be a no-op and must
        // not read the next test's handler.
        dispatcher.RunPosted();

        Assert.Empty(late);
    }

    [Fact]
    public void Dispose_WhenTheDispatcherCannotPost_ReleasesInlineAndReports()
    {
        var reported = 0;
        using var scope = RuntimeScope.With(unhandledError: _ => Interlocked.Increment(ref reported));

        var dispatcher = new UnavailableDispatcher();

        using var container = BuildContainer(dispatcher);
        var navigation = container.GetRequiredService<NavigationService>();
        navigation.NavigateTo<TestScreen>();
        var screen = Assert.IsType<TestScreen>(navigation.Current);

        navigation.Dispose();

        // The documented fallback: a dispatcher that cannot take the work does not keep the screen alive.
        Assert.Equal(1, screen.Destroyed);
        Assert.True(reported > 0);
    }

    [Fact]
    public async Task Dispose_WaitsForTheNavigationThatIsCreatingTheScreen()
    {
        var created = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var services = new ServiceCollection();
        services.AddSingleton(created);
        services.AddScoped<GatedCreateScreen>();
        services.AddScoped<FragmentService>();
        services.AddScoped<IFragmentService>(provider => provider.GetRequiredService<FragmentService>());

        using var container = services.BuildServiceProvider();
        var navigation = new NavigationService(container.GetRequiredService<IServiceScopeFactory>(), new ImmediateUiDispatcher());

        var navigationTask = navigation.NavigateToAsync<GatedCreateScreen>();
        var screen = Assert.IsType<GatedCreateScreen>(navigation.Current);
        await screen.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));

        navigation.Dispose();

        // The fire-and-forget shutdown still waits for the navigation that holds the mutation queue.
        Assert.Equal(0, screen.Destroyed);

        created.TrySetResult();

        await navigationTask.WaitAsync(TimeSpan.FromSeconds(5));
        await screen.DestroyedSignal.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.True(screen.CreatedFinished);
        Assert.Equal(1, screen.Destroyed);
        Assert.Null(navigation.Current);
    }

    [Fact]
    public async Task ShutdownAsync_WaitsForTheNavigationThatIsCreatingTheScreen()
    {
        var created = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var services = new ServiceCollection();
        services.AddSingleton(created);
        services.AddScoped<GatedCreateScreen>();
        services.AddScoped<FragmentService>();
        services.AddScoped<IFragmentService>(provider => provider.GetRequiredService<FragmentService>());

        using var container = services.BuildServiceProvider();
        var navigation = new NavigationService(container.GetRequiredService<IServiceScopeFactory>(), new ImmediateUiDispatcher());

        var navigationTask = navigation.NavigateToAsync<GatedCreateScreen>();
        var screen = Assert.IsType<GatedCreateScreen>(navigation.Current);
        await screen.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));

        var shutdown = navigation.ShutdownAsync();

        try
        {
            // The screen is still being created by a navigation that holds the mutation queue: the shutdown
            // must wait for that operation instead of detaching the stack under it.
            Assert.False(shutdown.IsCompleted);
            Assert.Equal(0, screen.Destroyed);
        }
        finally
        {
            created.TrySetResult();
        }

        await navigationTask.WaitAsync(TimeSpan.FromSeconds(5));
        await shutdown.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.True(screen.CreatedFinished);
        Assert.Equal(1, screen.Destroyed);
        Assert.Null(navigation.Current);
    }

    /// <summary>
    /// A dispatcher that accepted the work and then went away without running it: the task never completes.
    /// </summary>
    private sealed class LostDispatcher : IUiDispatcher
    {
        private readonly TaskCompletionSource _never = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private Action? _posted;

        public bool IsOnUiThread => false;

        public void Post(Action action)
        {
        }

        public void RunPosted() => _posted?.Invoke();

        public Task InvokeAsync(Action action)
        {
            _posted = action;

            return _never.Task;
        }

        public Task<T> InvokeAsync<T>(Func<T> action) => _never.Task.ContinueWith(_ => default(T)!);

        public Task InvokeAsync(Func<Task> action) => _never.Task;

        public void Send(Action action)
        {
        }

        public T Send<T>(Func<T> action) => default!;
    }

    /// <summary>
    /// A dispatcher of a host that is already shutting down: both marshalling paths refuse the work.
    /// </summary>
    private sealed class UnavailableDispatcher : IUiDispatcher
    {
        public bool IsOnUiThread => false;

        public void Post(Action action) => throw new InvalidOperationException("The dispatcher is gone.");

        public Task InvokeAsync(Action action) => throw new InvalidOperationException("The dispatcher is gone.");

        public Task<T> InvokeAsync<T>(Func<T> action) => throw new InvalidOperationException("The dispatcher is gone.");

        public Task InvokeAsync(Func<Task> action) => throw new InvalidOperationException("The dispatcher is gone.");

        public void Send(Action action) => throw new InvalidOperationException("The dispatcher is gone.");

        public T Send<T>(Func<T> action) => throw new InvalidOperationException("The dispatcher is gone.");
    }
}

/// <summary>
/// Screen whose creation is held open by the test, so a shutdown racing with the navigation is visible.
/// </summary>
public sealed class GatedCreateScreen : ViewModel
{
    private readonly TaskCompletionSource _created;

    public GatedCreateScreen(TaskCompletionSource created) => _created = created;

    public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public bool CreatedFinished { get; private set; }

    public TaskCompletionSource DestroyedSignal { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public int Destroyed { get; private set; }

    public override async Task OnCreatedAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        Started.TrySetResult();
        await _created.Task.ConfigureAwait(true);

        CreatedFinished = true;
    }

    public override void OnDestroy()
    {
        Destroyed++;
        DestroyedSignal.TrySetResult();
    }
}

/// <summary>
/// Screen with a scoped dependency and a destroy hook that records its thread: a shutdown that moves the
/// hook to the caller is visible.
/// </summary>
public sealed class ProbeShutdownScreen : ViewModel
{
    public ProbeShutdownScreen(ScopedProbe probe) => _ = probe;

    public int Destroyed { get; private set; }

    public int? DestroyThreadId { get; private set; }

    public override void OnDestroy()
    {
        Destroyed++;
        DestroyThreadId = Environment.CurrentManagedThreadId;
    }
}

/// <summary>
/// Screen whose tear-down is not finished by the synchronous hook: the async part waits for the test, so a
/// shutdown that completes too early is visible.
/// </summary>
public sealed class AsyncDestroyScreen : ViewModel
{
    private readonly TaskCompletionSource _release;

    public AsyncDestroyScreen(TaskCompletionSource release, ScopedProbe probe)
    {
        _release = release;
        _ = probe;
    }

    public bool DestroyHookFinished { get; private set; }

    public override async Task OnDestroyAsync(CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        await _release.Task.ConfigureAwait(true);

        DestroyHookFinished = true;
    }
}

/// <summary>
/// Counts the disposed scopes for the test: a scoped dependency cannot be a singleton the test holds.
/// </summary>
public sealed class ScopedProbeTracker
{
    private int _disposed;

    public int Disposed => Volatile.Read(ref _disposed);

    public void Increment() => Interlocked.Increment(ref _disposed);
}

/// <summary>
/// Scoped dependency of a screen: the scope of the screen is what has to dispose it.
/// </summary>
public sealed class ScopedProbe : IDisposable
{
    private readonly ScopedProbeTracker _tracker;

    public ScopedProbe(ScopedProbeTracker tracker) => _tracker = tracker;

    public void Dispose()
    {
        _tracker.Increment();
        GC.SuppressFinalize(this);
    }
}
