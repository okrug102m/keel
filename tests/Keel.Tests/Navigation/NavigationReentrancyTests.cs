using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// Two callers that move the same stack at the same time. The operations are serialized: a screen is never
/// paused, destroyed or replaced in the middle of another navigation, and neither call is lost.
/// </summary>
public class NavigationReentrancyTests
{
    [Fact]
    public async Task NavigateToAsync_WhileAnotherNavigationIsInFlight_WaitsForItAndKeepsTheHistory()
    {
        var probe = new NavigationOrderProbe();
        using var container = BuildContainer(probe);
        var navigation = CreateNavigation(container);

        navigation.NavigateTo<SuspendedGuardScreen>(saveHistory: true);
        var guard = Assert.IsType<SuspendedGuardScreen>(navigation.Current);

        var first = navigation.NavigateToAsync<QueuedFirstScreen>(saveHistory: true);
        await guard.Entered;

        var second = navigation.NavigateToAsync<QueuedSecondScreen>(saveHistory: true);

        // The second call is queued: while the first one waits for the guard it asks nothing and creates nothing.
        var ranWhileTheFirstWasWaiting = await CompletesWithinAsync(second, TimeSpan.FromMilliseconds(300));

        Assert.False(ranWhileTheFirstWasWaiting, "The second navigation ran inside the first one.");
        Assert.Equal(1, guard.Asks);
        Assert.DoesNotContain("created:QueuedSecondScreen", probe.Entries);

        guard.Answer();

        await first;
        await second;

        // The guard is asked once, and its answer is applied before the screens of both calls are created.
        Assert.Equal(
          ["guard:enter", "guard:exit", "created:QueuedFirstScreen", "created:QueuedSecondScreen"],
          probe.Entries);

        Assert.IsType<QueuedSecondScreen>(navigation.Current);
        Assert.True(navigation.CanGoBack);
        Assert.Equal(1, guard.Paused);
        Assert.Equal(0, guard.Destroyed);
    }

    [Fact]
    public async Task NavigateToAsync_ConcurrentCalls_LeaveBothScreensOnTheStack()
    {
        var probe = new NavigationOrderProbe();
        using var container = BuildContainer(probe);
        var navigation = CreateNavigation(container);

        navigation.NavigateTo<SuspendedGuardScreen>(saveHistory: true);
        var guard = Assert.IsType<SuspendedGuardScreen>(navigation.Current);

        var first = navigation.NavigateToAsync<QueuedFirstScreen>(saveHistory: true);
        await guard.Entered;
        var second = navigation.NavigateToAsync<QueuedSecondScreen>(saveHistory: true);

        guard.Answer();

        await Task.WhenAll(first, second);

        // No call is dropped: both screens are on the stack and going back visits them in the order they appeared.
        Assert.IsType<QueuedSecondScreen>(navigation.Current);

        await navigation.BackAsync();
        Assert.IsType<QueuedFirstScreen>(navigation.Current);

        await navigation.BackAsync();
        Assert.Same(guard, navigation.Current);
    }

    [Fact]
    public async Task NavigateToAsync_ManyConcurrentCalls_KeepTheStackConsistent()
    {
        const int calls = 12;

        var probe = new NavigationOrderProbe();
        using var container = BuildContainer(probe);
        var navigation = CreateNavigation(container);

        var navigations = Enumerable
          .Range(0, calls)
          .Select(_ => Task.Run(() => navigation.NavigateToAsync<QueuedFirstScreen>(saveHistory: true)))
          .ToArray();

        await Task.WhenAll(navigations);

        // Every call put its screen on the stack once: walking back visits all of them and none is repeated.
        List<IViewModel> visited = [navigation.Current!];

        while (navigation.CanGoBack)
        {
            await navigation.BackAsync();
            visited.Add(navigation.Current!);
        }

        Assert.Equal(calls, visited.Count);
        Assert.Equal(calls, visited.Distinct().Count());
    }

    private static async Task<bool> CompletesWithinAsync(Task task, TimeSpan timeout)
    {
        try
        {
            await task.WaitAsync(timeout);
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }

    private static ServiceProvider BuildContainer(NavigationOrderProbe probe)
    {
        var services = new ServiceCollection();
        services.AddSingleton(probe);
        services.AddScoped<SuspendedGuardScreen>();
        services.AddScoped<QueuedFirstScreen>();
        services.AddScoped<QueuedSecondScreen>();

        return services.BuildServiceProvider();
    }

    private static NavigationService CreateNavigation(ServiceProvider container)
    {
        return new NavigationService(container.GetRequiredService<IServiceScopeFactory>(), new ImmediateUiDispatcher());
    }
}

/// <summary>
/// Order in which the screens of the stack report themselves: a guard that is asked twice, or a screen created
/// by a navigation that should have waited, shows up as an entry in the wrong place.
/// </summary>
public sealed class NavigationOrderProbe
{
    private readonly object _gate = new();
    private readonly List<string> _entries = [];

    public IReadOnlyList<string> Entries
    {
        get
        {
            lock (_gate)
            {
                return [.. _entries];
            }
        }
    }

    public void Record(string entry)
    {
        lock (_gate)
        {
            _entries.Add(entry);
        }
    }
}

/// <summary>
/// Current screen of the stack whose guard answers only when the test says so: it keeps the first navigation
/// suspended in the middle of its work, which is where a second navigation used to slip in.
/// </summary>
public sealed class SuspendedGuardScreen : ViewModel, INavigationGuard
{
    private readonly NavigationOrderProbe _probe;
    private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _answer = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _asks;

    public SuspendedGuardScreen(NavigationOrderProbe probe)
    {
        _probe = probe ?? throw new ArgumentNullException(nameof(probe));
    }

    public Task Entered => _entered.Task;

    public int Asks => Volatile.Read(ref _asks);

    public int Paused { get; private set; }

    public int Destroyed { get; private set; }

    public async Task<bool> CanLeaveAsync(CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _asks);
        _probe.Record("guard:enter");
        _entered.TrySetResult();

        await _answer.Task.WaitAsync(cancellationToken);

        _probe.Record("guard:exit");

        return true;
    }

    public void Answer() => _answer.TrySetResult();

    public override void OnPause() => Paused++;

    public override void OnDestroy() => Destroyed++;
}

/// <summary>First screen of the two concurrent navigations.</summary>
public sealed class QueuedFirstScreen : ViewModel
{
    public QueuedFirstScreen(NavigationOrderProbe probe)
    {
        Probe = probe ?? throw new ArgumentNullException(nameof(probe));
    }

    public NavigationOrderProbe Probe { get; }

    public override void OnCreated() => Probe.Record("created:QueuedFirstScreen");
}

/// <summary>Second screen of the two concurrent navigations.</summary>
public sealed class QueuedSecondScreen : ViewModel
{
    public QueuedSecondScreen(NavigationOrderProbe probe)
    {
        Probe = probe ?? throw new ArgumentNullException(nameof(probe));
    }

    public NavigationOrderProbe Probe { get; }

    public override void OnCreated() => Probe.Record("created:QueuedSecondScreen");
}
