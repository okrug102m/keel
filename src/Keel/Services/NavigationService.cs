using Keel.Abstractions;
using Keel.Diagnostics;
using Keel.Tasks;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services;

/// <summary>
/// Screen stack. Every screen is resolved from its own service scope, which is disposed together with the
/// screen, so scoped dependencies live exactly as long as the screen.
/// </summary>
/// <remarks>
/// <para>
/// Synchronous methods (<see cref="NavigateTo{T}(bool)"/>, <see cref="NavigateToCached{T}"/>,
/// <see cref="Back()"/>) never block the calling thread: when every hook completes without suspending they
/// finish before returning, otherwise they start the operation and return, and it finishes on its own. Await
/// <see cref="NavigateToAsync{T}"/> or <see cref="BackAsync"/> when the outcome matters.
/// </para>
/// <para>
/// One instance is the root stack of the application; <see cref="CreateScope"/> builds another one over the
/// same container and ties it to the screen that asked for it. Cached screens live in the stack while they are
/// in use and outlive the history: leaving them only pauses them.
/// </para>
/// </remarks>
public sealed class NavigationService : INavigationService, IDisposable
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IRouteTable _routes;
    private readonly NavigationElement? _owner;
    private readonly List<NavigationElement> _history = [];
    private readonly Dictionary<Type, NavigationElement> _cache = [];

    public NavigationService(IServiceScopeFactory scopeFactory)
      : this(scopeFactory, NoRoutes.Instance, null)
    {
    }

    /// <summary>Creates the stack over a container and the routes of the application.</summary>
    /// <param name="scopeFactory">Container that builds a scope per screen.</param>
    /// <param name="routes">Routes declared with <c>[Route]</c>; the empty table when the application has none.</param>
    public NavigationService(IServiceScopeFactory scopeFactory, IRouteTable routes)
      : this(scopeFactory, routes, null)
    {
    }

    private NavigationService(IServiceScopeFactory scopeFactory, IRouteTable routes, NavigationElement? owner)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _routes = routes ?? throw new ArgumentNullException(nameof(routes));
        _owner = owner;
    }

    public event Action<IViewModel>? Navigated;

    public bool CanGoBack => _history.Count > 1;

    public IViewModel? Current => CurrentElement?.ViewModel;

    public IReadOnlyList<object> Cached => [.. _cache.Values.Select(element => (object)element.ViewModel)];

    private NavigationElement? CurrentElement => _history.Count == 0 ? null : _history[^1];

    public INavigationService CreateScope()
    {
        var scope = new NavigationService(_scopeFactory, _routes, CurrentElement);
        CurrentElement?.AddScope(scope);

        return scope;
    }

    public void NavigateTo<T>(bool saveHistory = false) where T : IViewModel
    {
        Start(NavigateToAsync<T>(null, saveHistory));
    }

    public void NavigateTo<T>(object? parameter, bool saveHistory = false) where T : IViewModel
    {
        Start(NavigateToAsync<T>(parameter, saveHistory));
    }

    public async Task NavigateToAsync<T>(
      object? parameter = null,
      bool saveHistory = false,
      CancellationToken cancellationToken = default) where T : IViewModel
    {
        _ = await NavigateCoreAsync(typeof(T), parameter, saveHistory, cancellationToken).ConfigureAwait(true);
    }

    /// <summary>
    /// Navigates to the screen declared with <c>[Route]</c>.
    /// </summary>
    /// <param name="route">Route text, exactly as the attribute declares it.</param>
    /// <param name="parameter">Value the screen receives in <c>OnNavigatedTo</c>.</param>
    /// <param name="saveHistory">Whether the current screen stays on the stack, paused.</param>
    /// <param name="cancellationToken">Cancels the call before the screen is created.</param>
    /// <returns>
    /// <c>true</c> when the stack moved; <c>false</c> when the route is unknown or the current screen refused to
    /// leave — the same answer <see cref="TryGoBack"/> gives, so a deep link does not throw on a refusal.
    /// </returns>
    public Task<bool> NavigateToAsync(
      string route,
      object? parameter = null,
      bool saveHistory = false,
      CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);

        return _routes.TryResolve(route, out var viewModelType)
          ? NavigateCoreAsync(viewModelType, parameter, saveHistory, cancellationToken)
          : Task.FromResult(false);
    }

    private async Task<bool> NavigateCoreAsync(
      Type viewModelType,
      object? parameter,
      bool saveHistory,
      CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // A screen that does not want to leave (unsaved changes) leaves the stack as it is.
        if (!await CanLeaveCurrentAsync(cancellationToken).ConfigureAwait(true))
        {
            return false;
        }

        if (!saveHistory)
        {
            await ClearHistoryAsync().ConfigureAwait(true);
        }

        var previous = CurrentElement;
        var wasPaused = previous?.IsPaused == true;

        if (previous is not null)
        {
            await previous.PauseAsync().ConfigureAwait(true);
        }

        // Only resume the screen we paused ourselves: a screen that was already paused belongs to an
        // older navigation and must stay paused if this one fails.
        var pausedByUs = previous is not null && !wasPaused;
        NavigationElement? element = null;

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            element = Create(viewModelType, parameter, cached: false);
            _history.Add(element);

            element.NotifyNavigatedTo();
            element.ViewModel.OnCreated();
            Navigated?.Invoke(element.ViewModel);

            await element.ViewModel.OnCreatedAsync(element.LifetimeToken).ConfigureAwait(true);
        }
        catch
        {
            // A half-created screen must not stay on the stack with a live scope.
            if (element is not null)
            {
                if (_history.Count > 0 && ReferenceEquals(_history[^1], element))
                {
                    _history.RemoveAt(_history.Count - 1);
                }

                await DestroyElementAsync(element).ConfigureAwait(true);
            }

            if (pausedByUs && previous is not null)
            {
                previous.Resume();
                Navigated?.Invoke(previous.ViewModel);
            }

            throw;
        }

        return true;
    }

    public void NavigateToCached<T>(object? parameter = null) where T : IViewModel
    {
        Start(NavigateToCachedAsync<T>(parameter));
    }

    public bool RemoveCached<T>() where T : IViewModel
    {
        if (!_cache.Remove(typeof(T), out var element))
        {
            return false;
        }

        var wasCurrent = ReferenceEquals(CurrentElement, element);
        _history.Remove(element);
        DestroyCached(element);

        if (wasCurrent)
        {
            ResumeCurrent();
        }

        return true;
    }

    public void ClearCache()
    {
        if (_cache.Count == 0)
        {
            return;
        }

        var elements = _cache.Values.ToArray();
        _cache.Clear();

        var wasCurrent = elements.Contains(CurrentElement);

        foreach (var element in elements)
        {
            _history.Remove(element);
            DestroyCached(element);
        }

        if (wasCurrent)
        {
            ResumeCurrent();
        }
    }

    public void Back()
    {
        Start(BackAsync(null));
    }

    /// <summary>
    /// Goes back in the nested stack of the current screen first, then in this one: the work area a screen
    /// owns is closer to what the user is looking at than the history around that screen.
    /// </summary>
    /// <returns><c>true</c> when a screen was closed.</returns>
    public bool TryGoBack()
    {
        if (CurrentElement is { } element && element.TryGoBackInScopes())
        {
            return true;
        }

        if (!CanGoBack)
        {
            return false;
        }

        Back();
        return true;
    }

    public void Back(object? result)
    {
        Start(BackAsync(result));
    }

    public async Task BackAsync(object? result = null, CancellationToken cancellationToken = default)
    {
        if (!CanGoBack)
        {
            throw new InvalidOperationException(ErrorMessages.NoPreviousScreen);
        }

        // Cancellation must not destroy the screen the caller is still looking at.
        cancellationToken.ThrowIfCancellationRequested();

        if (!await CanLeaveCurrentAsync(cancellationToken).ConfigureAwait(true))
        {
            return;
        }

        try
        {
            await RemoveTopAsync().ConfigureAwait(true);
        }
        catch
        {
            // The top screen is gone; make sure the one below it is live again before reporting the failure.
            CurrentElement?.Resume();
            throw;
        }

        var element = CurrentElement!;
        element.Resume();
        element.NotifyNavigatedBack(result);
        Navigated?.Invoke(element.ViewModel);
    }

    /// <summary>
    /// Destroys every screen of the stack and the whole cache. Called when the application shuts down or when
    /// the screen that owns the nested stack is destroyed.
    /// </summary>
    public void Dispose()
    {
        GC.SuppressFinalize(this);

        _owner?.RemoveScope(this);

        var elements = new List<NavigationElement>(_history);

        foreach (var element in _cache.Values)
        {
            if (!elements.Contains(element))
            {
                elements.Add(element);
            }
        }

        _history.Clear();
        _cache.Clear();

        foreach (var element in elements)
        {
            // The task frees the screen itself: waiting for it here would block the thread the UI lives on.
            Start(ShutdownElementAsync(element));
        }
    }

    private async Task NavigateToCachedAsync<T>(object? parameter, CancellationToken cancellationToken = default)
      where T : IViewModel
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!await CanLeaveCurrentAsync(cancellationToken).ConfigureAwait(true))
        {
            return;
        }

        if (!_cache.TryGetValue(typeof(T), out var element))
        {
            element = Create(typeof(T), parameter, cached: true);
            _cache.Add(typeof(T), element);

            element.NotifyNavigatedTo();
            element.ViewModel.OnCreated();
            await element.ViewModel.OnCreatedAsync(element.LifetimeToken).ConfigureAwait(true);
        }

        if (ReferenceEquals(CurrentElement, element))
        {
            return;
        }

        // The screen is already in the history: destroy everything above it and return to it. Cached
        // screens are only paused, so the state of the section stays alive.
        var index = _history.IndexOf(element);

        if (index >= 0)
        {
            while (_history.Count > index + 1)
            {
                await RemoveTopAsync().ConfigureAwait(true);
            }
        }
        else
        {
            if (CurrentElement is { } previous)
            {
                await previous.PauseAsync().ConfigureAwait(true);
            }

            _history.Add(element);
        }

        element.Resume();
        Navigated?.Invoke(element.ViewModel);
    }

    /// <summary>
    /// Drops the whole history: ordinary screens are destroyed, cached ones are only paused and leave the
    /// history, so the cache keeps their state.
    /// </summary>
    private async Task ClearHistoryAsync()
    {
        while (_history.Count > 0)
        {
            var element = _history[^1];
            _history.RemoveAt(_history.Count - 1);

            if (element.IsCached)
            {
                await element.PauseAsync().ConfigureAwait(true);
                continue;
            }

            await ReleaseElementAsync(element).ConfigureAwait(true);
        }
    }

    private async Task RemoveTopAsync()
    {
        var element = _history[^1];
        _history.RemoveAt(_history.Count - 1);

        if (element.IsCached)
        {
            await element.PauseAsync().ConfigureAwait(true);
            return;
        }

        await ReleaseElementAsync(element).ConfigureAwait(true);
    }

    private static async Task ReleaseElementAsync(NavigationElement element)
    {
        try
        {
            await element.PauseAsync().ConfigureAwait(true);
            element.ViewModel.OnDestroy();

            // The lifetime token is still alive here: the hook may still need it to finish.
            await element.ViewModel.OnDestroyAsync(element.LifetimeToken).ConfigureAwait(true);
        }
        finally
        {
            element.CancelLifetime();
            element.DisposeScopes();
            element.Scope.Dispose();
            Release(element);
        }
    }

    /// <summary>
    /// Destroys a screen that never finished opening. Cleanup failures are swallowed: the navigation
    /// failure is the one the caller has to see.
    /// </summary>
    private static async Task DestroyElementAsync(NavigationElement element)
    {
        try
        {
            element.Pause();
            element.ViewModel.OnDestroy();
            await element.ViewModel.OnDestroyAsync(element.LifetimeToken).ConfigureAwait(true);
        }
        catch
        {
            // The original navigation exception is rethrown by the caller.
        }
        finally
        {
            element.CancelLifetime();
            element.DisposeScopes();
            element.Scope.Dispose();
            Release(element);
        }
    }

    /// <summary>
    /// Destroys a cached screen that leaves the cache: the same hooks as a normal close, without touching the
    /// history. The screen is released by the task, so the caller is never blocked on an asynchronous hook.
    /// </summary>
    private static void DestroyCached(NavigationElement element) => Start(DestroyCachedAsync(element));

    /// <summary>
    /// Destroys one screen of a stack that is going away: a failure does not stop the shutdown and does not
    /// stay silent, and the scope is disposed whatever the hooks do.
    /// </summary>
    private static async Task ShutdownElementAsync(NavigationElement element)
    {
        try
        {
            element.Pause();
            element.ViewModel.OnDestroy();
            await element.ViewModel.OnDestroyAsync(element.LifetimeToken).ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            Report(exception);
        }
        finally
        {
            element.CancelLifetime();
            element.DisposeScopes();
            element.Scope.Dispose();
            Release(element);
        }
    }

    private static async Task DestroyCachedAsync(NavigationElement element)
    {
        try
        {
            element.Pause();
            element.ViewModel.OnDestroy();
            await element.ViewModel.OnDestroyAsync(element.LifetimeToken).ConfigureAwait(true);
        }
        finally
        {
            element.CancelLifetime();
            element.DisposeScopes();
            element.Scope.Dispose();
            Release(element);
        }
    }

    /// <summary>
    /// Runs an operation started by a synchronous method. A task that already finished keeps the old
    /// behaviour, including its exception; a task that is still running is left to finish on its own, so the
    /// calling thread — usually the UI thread — is never blocked and cannot deadlock.
    /// </summary>
    private static void Start(Task task)
    {
        if (task.IsCompleted)
        {
            task.GetAwaiter().GetResult();
            return;
        }

        // The application sink will see the error: it does not come back here, the thread is released.
        task.FireAndForget();
    }

    /// <summary>
    /// Routes a failure of the shutdown to the application receiver; a broken receiver does not abort the
    /// release of the remaining screens.
    /// </summary>
    private static void Report(Exception exception)
    {
        try
        {
            KeelRuntime.UnhandledError?.Invoke(exception);
        }
        catch (Exception)
        {
            // The sink failed: the original error will not come back, but the screen is still released.
        }
    }

    private void ResumeCurrent()
    {
        if (CurrentElement is not { } element)
        {
            return;
        }

        element.Resume();
        Navigated?.Invoke(element.ViewModel);
    }

    /// <summary>
    /// Asks the current screen whether it may be left: a screen without <see cref="INavigationGuard"/> always
    /// allows it, and a refusal keeps it current and leaves the stack untouched.
    /// </summary>
    private async Task<bool> CanLeaveCurrentAsync(CancellationToken cancellationToken)
    {
        return CurrentElement?.ViewModel is not INavigationGuard guard
          || await guard.CanLeaveAsync(cancellationToken).ConfigureAwait(true);
    }

    private NavigationElement Create(Type viewModelType, object? parameter, bool cached)
    {
        var element = NavigationElement.Create(_scopeFactory.CreateScope(), viewModelType, parameter, cached);
        Claim(element);

        return element;
    }

    /// <summary>
    /// Records the owner of the screen instance and refuses a second owner: the same screen in two stacks or
    /// caches would receive two lifecycles.
    /// </summary>
    private void Claim(NavigationElement element)
    {
        if (ScreenOwnership.TryClaim(element.ViewModel, this))
        {
            return;
        }

        element.Scope.Dispose();

        throw new InvalidOperationException(
          $"Screen '{element.ViewModel.GetType().Name}' already belongs to another navigation stack.");
    }

    private static void Release(NavigationElement element) => ScreenOwnership.Release(element.ViewModel);

    internal void ParentPaused() => CurrentElement?.Pause();

    internal Task ParentPausedAsync() => CurrentElement?.PauseAsync() ?? Task.CompletedTask;

    internal void ParentResumed() => CurrentElement?.Resume();
}

