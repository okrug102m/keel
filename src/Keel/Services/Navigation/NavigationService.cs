using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services.Navigation;

/// <summary>
/// Screen stack. Every screen is resolved from its own service scope, which is disposed together with the
/// screen, so scoped dependencies live exactly as long as the screen.
/// </summary>
/// <remarks>
/// Synchronous methods start the operation and return; await the async forms when the outcome matters. One
/// instance is the root stack; <see cref="CreateScope"/> builds a nested stack over the same container.
/// Operations that move the stack run one at a time through <see cref="NavigationGate"/>.
/// </remarks>
public sealed class NavigationService : INavigationService, IDisposable
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IRouteTable _routes;
    private readonly IUiDispatcher _dispatcher;
    private readonly NavigationElement? _owner;
    private readonly NavigationGate _gate = new();
    private readonly NavigationStack _stack;
    private readonly NavigationCache _cache;
    private readonly NavigationHistory _history;
    private readonly NavigationMover _mover;
    private readonly NavigationShutdown _shutdown;

    /// <summary>
    /// Creates the stack for a host without a UI thread: a test, a console host or a background service.
    /// </summary>
    /// <remarks>
    /// The stack gets <see cref="ImmediateUiDispatcher"/>, so every pause, resume and destroy runs inline on
    /// the calling thread. A real UI application must pass its dispatcher through
    /// <see cref="NavigationService(IServiceScopeFactory, IUiDispatcher)"/>.
    /// </remarks>
    /// <param name="scopeFactory">Container that builds a scope per screen.</param>
    [Obsolete("Use the constructor that takes IUiDispatcher; this overload is removed in v6.")]
    public NavigationService(IServiceScopeFactory scopeFactory)
      : this(scopeFactory, NoRoutes.Instance, null, new ImmediateUiDispatcher())
    {
    }

    /// <summary>Creates the stack over a container and the routes of the application.</summary>
    /// <remarks>Same non-UI contract as <see cref="NavigationService(IServiceScopeFactory)"/>.</remarks>
    /// <param name="scopeFactory">Container that builds a scope per screen.</param>
    /// <param name="routes">Routes declared with <c>[Route]</c>; the empty table when the application has none.</param>
    public NavigationService(IServiceScopeFactory scopeFactory, IRouteTable routes)
      : this(scopeFactory, routes, null, new ImmediateUiDispatcher())
    {
    }

    /// <summary>Creates the stack over a container and the dispatcher that owns the screens.</summary>
    /// <param name="scopeFactory">Container that builds a scope per screen.</param>
    /// <param name="dispatcher">Dispatcher of the thread that owns the UI objects of the screens.</param>
    public NavigationService(IServiceScopeFactory scopeFactory, IUiDispatcher dispatcher)
      : this(scopeFactory, NoRoutes.Instance, null, dispatcher)
    {
    }

    /// <summary>Creates the stack over a container, the routes and the dispatcher that owns the screens.</summary>
    /// <param name="scopeFactory">Container that builds a scope per screen.</param>
    /// <param name="routes">Routes declared with <c>[Route]</c>; the empty table when the application has none.</param>
    /// <param name="dispatcher">Dispatcher of the thread that owns the UI objects of the screens.</param>
    public NavigationService(IServiceScopeFactory scopeFactory, IRouteTable routes, IUiDispatcher dispatcher)
      : this(scopeFactory, routes, null, dispatcher)
    {
    }

    private NavigationService(
      IServiceScopeFactory scopeFactory,
      IRouteTable routes,
      NavigationElement? owner,
      IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(scopeFactory);
        ArgumentNullException.ThrowIfNull(routes);
        ArgumentNullException.ThrowIfNull(dispatcher);

        _scopeFactory = scopeFactory;
        _routes = routes;
        _dispatcher = dispatcher;
        _owner = owner;
        _stack = new NavigationStack(_gate.Lock);
        _cache = new NavigationCache(_gate.Lock);
        _history = new NavigationHistory(_stack, OnNavigated);

        var factory = new NavigationFactory(scopeFactory, this);
        var release = new NavigationRelease(_stack, _cache, _gate.Lock, DetachFromOwner);
        _mover = new NavigationMover(_gate, _stack, _cache, factory, _history, OnNavigated, this);
        _shutdown = new NavigationShutdown(_gate, release, dispatcher, owner is not null);
    }

    public event Action<IViewModel>? Navigated;

    public bool CanGoBack => _history.CanGoBack;

    public IViewModel? Current => _history.Current?.ViewModel;

    public IReadOnlyList<object> Cached =>
      [.. _cache.Snapshot().Select(element => (object)element.ViewModel)];

    public INavigationService CreateScope()
    {
        _gate.ThrowIfDisposed(this);

        var current = _history.Current;
        var scope = new NavigationService(_scopeFactory, _routes, current, _dispatcher);
        current?.AddScope(scope);

        return scope;
    }

    public void NavigateTo<T>(bool saveHistory = false) where T : IViewModel
    {
        _gate.ThrowIfDisposed(this);
        NavigationLifetime.Start(_mover.NavigateAsync(typeof(T), null, saveHistory, CancellationToken.None));
    }

    public void NavigateTo<T>(object? parameter, bool saveHistory = false) where T : IViewModel
    {
        _gate.ThrowIfDisposed(this);
        NavigationLifetime.Start(_mover.NavigateAsync(typeof(T), parameter, saveHistory, CancellationToken.None));
    }

    public async Task NavigateToAsync<T>(
      object? parameter = null,
      bool saveHistory = false,
      CancellationToken cancellationToken = default) where T : IViewModel
    {
        _gate.ThrowIfDisposed(this);
        _ = await _mover.NavigateAsync(typeof(T), parameter, saveHistory, cancellationToken).ConfigureAwait(true);
    }

    /// <summary>
    /// Navigates to the screen declared with <c>[Route]</c>. An unknown route or a refused leave returns
    /// <c>false</c>; a deep link does not throw for a refusal.
    /// </summary>
    /// <param name="route">Route text, exactly as the attribute declares it.</param>
    /// <param name="parameter">Value the screen receives in <c>OnNavigatedTo</c>.</param>
    /// <param name="saveHistory">Whether the current screen stays on the stack, paused.</param>
    /// <param name="cancellationToken">Cancels the call before the screen is created.</param>
    public Task<bool> NavigateToAsync(
      string route,
      object? parameter = null,
      bool saveHistory = false,
      CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);
        _gate.ThrowIfDisposed(this);

        return _routes.TryResolve(route, out var viewModelType)
          ? _mover.NavigateAsync(viewModelType, parameter, saveHistory, cancellationToken)
          : Task.FromResult(false);
    }

    public void NavigateToCached<T>(object? parameter = null) where T : IViewModel
    {
        _gate.ThrowIfDisposed(this);
        NavigationLifetime.Start(_mover.NavigateCachedAsync<T>(parameter, CancellationToken.None));
    }

    public bool RemoveCached<T>() where T : IViewModel
    {
        _gate.ThrowIfDisposed(this);

        NavigationElement element;
        bool wasCurrent;

        lock (_gate.Lock)
        {
            if (_cache.Remove(typeof(T)) is not { } cached)
            {
                return false;
            }

            element = cached;
            wasCurrent = ReferenceEquals(_stack.Current, element);
            _stack.Remove(element);
        }

        _shutdown.Post(() =>
        {
            NavigationLifetime.DestroyCached(element);

            if (wasCurrent)
            {
                _history.ResumeCurrent();
            }
        });

        return true;
    }

    public void ClearCache()
    {
        _gate.ThrowIfDisposed(this);

        NavigationElement[] elements;
        bool wasCurrent;

        lock (_gate.Lock)
        {
            if (_cache.Count == 0)
            {
                return;
            }

            elements = _cache.DetachAll();
            wasCurrent = _stack.Current is { } top && elements.Contains(top);

            foreach (var element in elements)
            {
                _stack.Remove(element);
            }
        }

        _shutdown.Post(() =>
        {
            foreach (var element in elements)
            {
                NavigationLifetime.DestroyCached(element);
            }

            if (wasCurrent)
            {
                _history.ResumeCurrent();
            }
        });
    }

    public void Back()
    {
        _gate.ThrowIfDisposed(this);
        _shutdown.Post(() => NavigationLifetime.Start(_mover.BackAsync(null, CancellationToken.None)));
    }

    /// <summary>
    /// Goes back in the nested stack of the current screen first, then in this one.
    /// </summary>
    /// <returns><c>true</c> when a screen was closed.</returns>
    public bool TryGoBack()
    {
        _gate.ThrowIfDisposed(this);

        if (_history.Current is { } element && element.TryGoBackInScopes())
        {
            return true;
        }

        if (!_history.CanGoBack)
        {
            return false;
        }

        Back();
        return true;
    }

    public void Back(object? result)
    {
        _gate.ThrowIfDisposed(this);
        _shutdown.Post(() => NavigationLifetime.Start(_mover.BackAsync(result, CancellationToken.None)));
    }

    public async Task BackAsync(object? result = null, CancellationToken cancellationToken = default)
    {
        _gate.ThrowIfDisposed(this);
        await _mover.BackAsync(result, cancellationToken).ConfigureAwait(true);
    }

    /// <summary>
    /// Destroys every screen of the stack and the whole cache. Safe to call more than once.
    /// </summary>
    public void Dispose()
    {
        GC.SuppressFinalize(this);

        if (_gate.MarkDisposed())
        {
            _shutdown.Start();
        }
    }

    /// <summary>
    /// Destroys every screen and completes when the thread that owns them has done it.
    /// </summary>
    /// <param name="cancellationToken">Stops waiting for the UI thread; the shutdown itself is not undone.</param>
    public Task ShutdownAsync(CancellationToken cancellationToken = default)
    {
        return _gate.MarkDisposed()
          ? _shutdown.ShutdownAsync(cancellationToken)
          : _shutdown.Completion.WaitAsync(cancellationToken);
    }

    internal void ParentPaused() => _history.Current?.Pause();

    internal Task ParentPausedAsync() => _history.Current?.PauseAsync() ?? Task.CompletedTask;

    internal void ParentResumed() => _history.Current?.Resume();

    private void OnNavigated(IViewModel viewModel) => Navigated?.Invoke(viewModel);

    private void DetachFromOwner() => _owner?.RemoveScope(this);
}
