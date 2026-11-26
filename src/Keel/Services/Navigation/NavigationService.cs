using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services.Navigation;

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
/// <para>
/// Operations that move the stack — navigation, going back and the cached variants — run one at a time. A call
/// that arrives while another one is still running waits for its turn instead of being dropped or applied in
/// the middle of the running operation, so the history and the cache are only ever changed by one operation at
/// a time. The wait is asynchronous: the calling thread — the UI thread — is released, and the synchronous
/// methods start the operation and return. The queue belongs to the stack, so the nested stack of a screen
/// (<see cref="CreateScope"/>) is not held up by the stack around it.
/// </para>
/// <para>
/// The queue is not reentrant. A navigation started from a hook of the operation that is running — an awaited
/// <see cref="NavigateToAsync{T}"/> inside <c>OnCreatedAsync</c>, <c>CanLeaveAsync</c> or <c>OnPauseAsync</c>
/// of a screen of the same stack — waits for that operation, which waits for the hook. Start it without
/// awaiting it (the synchronous <see cref="NavigateTo{T}(bool)"/> starts the operation and returns) or move
/// the nested stack instead.
/// </para>
/// </remarks>
public sealed class NavigationService : INavigationService, IDisposable
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IRouteTable _routes;
    private readonly IUiDispatcher _dispatcher;
    private readonly NavigationElement? _owner;
    private readonly NavigationStack _stack;
    private readonly NavigationCache _cache;
    private readonly NavigationRelease _release;

    // Guards the history, the cache and the disposed flag: every read and write of the two collections happens
    // under it, so a cache removal from another thread cannot corrupt the stack while a navigation is in
    // flight. The stack and the cache lock it as well; Lock is reentrant, so a composite operation can hold it
    // across several of their calls.
    private readonly Lock _gate = new();

    // One operation that moves the stack at a time. Held across the hooks, so a second caller waits for the
    // whole operation instead of interleaving with it. Not disposed with the stack: a call may still be waiting
    // for its turn when Dispose runs, and the semaphore allocates no handle until AvailableWaitHandle is used.
    private readonly SemaphoreSlim _mutations = new(1, 1);
    private bool _disposed;

    /// <summary>
    /// Creates the stack for a host without a UI thread: a test, a console host or a background service.
    /// </summary>
    /// <remarks>
    /// The stack gets <see cref="ImmediateUiDispatcher"/>, so nothing is marshalled: every pause, resume and
    /// destroy runs inline on the calling thread and <see cref="IUiDispatcher.IsOnUiThread"/> is always true.
    /// A real UI application must pass its dispatcher through
    /// <see cref="NavigationService(IServiceScopeFactory, IUiDispatcher)"/> or
    /// <see cref="NavigationService(IServiceScopeFactory, IRouteTable, IUiDispatcher)"/>; with this constructor
    /// a background thread would free the screens itself.
    /// </remarks>
    /// <param name="scopeFactory">Container that builds a scope per screen.</param>
    public NavigationService(IServiceScopeFactory scopeFactory)
      : this(scopeFactory, NoRoutes.Instance, null, new ImmediateUiDispatcher())
    {
    }

    /// <summary>Creates the stack over a container and the routes of the application.</summary>
    /// <remarks>
    /// Same non-UI contract as <see cref="NavigationService(IServiceScopeFactory)"/>: the empty dispatcher
    /// runs every release inline. Pass <see cref="IUiDispatcher"/> for an application that has a UI thread.
    /// </remarks>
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
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _routes = routes ?? throw new ArgumentNullException(nameof(routes));
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        _owner = owner;
        _stack = new NavigationStack(_gate);
        _cache = new NavigationCache(_gate);
        _release = new NavigationRelease(_stack, _cache, _gate, DetachFromOwner);
    }

    public event Action<IViewModel>? Navigated;

    public bool CanGoBack => _stack.CanGoBack;

    public IViewModel? Current => CurrentElement?.ViewModel;

    public IReadOnlyList<object> Cached =>
      [.. _cache.Snapshot().Select(element => (object)element.ViewModel)];

    private NavigationElement? CurrentElement => _stack.Current;

    public INavigationService CreateScope()
    {
        ThrowIfDisposed();

        var current = CurrentElement;
        var scope = new NavigationService(_scopeFactory, _routes, current, _dispatcher);
        current?.AddScope(scope);

        return scope;
    }

    public void NavigateTo<T>(bool saveHistory = false) where T : IViewModel
    {
        ThrowIfDisposed();
        NavigationLifetime.Start(NavigateToAsync<T>(null, saveHistory));
    }

    public void NavigateTo<T>(object? parameter, bool saveHistory = false) where T : IViewModel
    {
        ThrowIfDisposed();
        NavigationLifetime.Start(NavigateToAsync<T>(parameter, saveHistory));
    }

    public async Task NavigateToAsync<T>(
      object? parameter = null,
      bool saveHistory = false,
      CancellationToken cancellationToken = default) where T : IViewModel
    {
        ThrowIfDisposed();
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
        ThrowIfDisposed();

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
        await _mutations.WaitAsync(cancellationToken).ConfigureAwait(true);

        try
        {
            ThrowIfDisposed();

            return await NavigateCoreExclusiveAsync(viewModelType, parameter, saveHistory, cancellationToken)
              .ConfigureAwait(true);
        }
        finally
        {
            _mutations.Release();
        }
    }

    private async Task<bool> NavigateCoreExclusiveAsync(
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
            _stack.Push(element);

            element.NotifyNavigatedTo();
            element.NotifyCreated();
            Navigated?.Invoke(element.ViewModel);

            await element.NotifyCreatedAsync().ConfigureAwait(true);
        }
        catch
        {
            // A half-created screen must not stay on the stack with a live scope.
            if (element is not null)
            {
                _ = _stack.TryPop(element);

                await NavigationLifetime.DestroyElementAsync(element).ConfigureAwait(true);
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
        ThrowIfDisposed();
        NavigationLifetime.Start(NavigateToCachedAsync<T>(parameter));
    }

    public bool RemoveCached<T>() where T : IViewModel
    {
        ThrowIfDisposed();

        NavigationElement element;
        bool wasCurrent;

        lock (_gate)
        {
            if (_cache.Remove(typeof(T)) is not { } cached)
            {
                return false;
            }

            element = cached;
            wasCurrent = ReferenceEquals(_stack.Current, element);
            _stack.Remove(element);
        }

        // The stack forgets the screen at once, but only the thread that owns it may run its destroy.
        ReleaseOnOwnerThread(() =>
        {
            NavigationLifetime.DestroyCached(element);

            if (wasCurrent)
            {
                ResumeCurrent();
            }
        });

        return true;
    }

    public void ClearCache()
    {
        ThrowIfDisposed();

        NavigationElement[] elements;
        bool wasCurrent;

        lock (_gate)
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

        ReleaseOnOwnerThread(() =>
        {
            foreach (var element in elements)
            {
                NavigationLifetime.DestroyCached(element);
            }

            if (wasCurrent)
            {
                ResumeCurrent();
            }
        });
    }

    public void Back()
    {
        ThrowIfDisposed();
        ReleaseOnOwnerThread(() => NavigationLifetime.Start(BackAsync(null)));
    }

    /// <summary>
    /// Goes back in the nested stack of the current screen first, then in this one: the work area a screen
    /// owns is closer to what the user is looking at than the history around that screen.
    /// </summary>
    /// <returns><c>true</c> when a screen was closed.</returns>
    public bool TryGoBack()
    {
        ThrowIfDisposed();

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
        ThrowIfDisposed();
        ReleaseOnOwnerThread(() => NavigationLifetime.Start(BackAsync(result)));
    }

    public async Task BackAsync(object? result = null, CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();

        await _mutations.WaitAsync(cancellationToken).ConfigureAwait(true);

        try
        {
            ThrowIfDisposed();

            await BackExclusiveAsync(result, cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            _mutations.Release();
        }
    }

    private async Task BackExclusiveAsync(object? result, CancellationToken cancellationToken)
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
    /// the screen that owns the nested stack is destroyed. Safe to call more than once.
    /// </summary>
    /// <remarks>
    /// A caller on the UI thread frees the screens inline; another thread queues the work. A navigation that is
    /// still running finishes first, so the screen it creates is part of the release. A caller that has to know
    /// when the screens are gone uses <see cref="ShutdownAsync"/>.
    /// </remarks>
    public void Dispose()
    {
        GC.SuppressFinalize(this);

        if (!MarkDisposed())
        {
            return;
        }

        NavigationLifetime.Start(ShutdownCoreAsync());
    }

    /// <summary>
    /// Destroys every screen of the stack and completes when the thread that owns them has done it. The way to
    /// shut a stack down at exit and wait for the release; <see cref="Dispose"/> is the fire-and-forget form.
    /// </summary>
    /// <remarks>
    /// <para>
    /// After a <see cref="Dispose"/> the screens may still be queued on the dispatcher: this method awaits that
    /// same release instead of starting a second one.
    /// </para>
    /// <para>
    /// A dispatcher that refuses the work is reported to <see cref="Keel.Runtime.KeelRuntime.UnhandledError"/>
    /// and the release runs inline, so the returned task always completes unless
    /// <paramref name="cancellationToken"/> cancels it. The shutdown waits for a running navigation, so the
    /// screen it creates is released too; like the queue itself, that wait is not reentrant, and a shutdown
    /// started inside a hook of the same stack must not be awaited.
    /// </para>
    /// </remarks>
    /// <param name="cancellationToken">Stops waiting for the UI thread; the shutdown itself is not undone.</param>
    /// <returns>A task that completes when the screens are paused and destroyed.</returns>
    public Task ShutdownAsync(CancellationToken cancellationToken = default)
    {
        if (!MarkDisposed())
        {
            return _release.Completion.WaitAsync(cancellationToken);
        }

        return ShutdownCoreAsync().WaitAsync(cancellationToken);
    }

    /// <summary>
    /// Takes the mutation queue before detaching the screens: a navigation that is still running may create and
    /// push a screen after this shutdown has been requested, and that screen has to be part of the release.
    /// </summary>
    private async Task ShutdownCoreAsync()
    {
        await _mutations.WaitAsync().ConfigureAwait(false);

        try
        {
            var elements = _release.DetachAll();

            if (elements.Count == 0 && _owner is null)
            {
                _release.Complete();
                return;
            }

            await ReleaseOnOwnerThreadAsync(elements, CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            _mutations.Release();
        }
    }

    /// <summary>
    /// Freeing a screen is the work of the thread that owns its UI objects: a caller already there runs it
    /// inline, another thread queues it. When the dispatcher refuses the work — it is already gone during
    /// shutdown — the failure goes to <see cref="Keel.Runtime.KeelRuntime.UnhandledError"/> and the work runs
    /// inline, so a dead dispatcher cannot keep a screen alive.
    /// </summary>
    private void ReleaseOnOwnerThread(Action release)
    {
        ArgumentNullException.ThrowIfNull(release);

        if (_dispatcher.IsOnUiThread)
        {
            release();
            return;
        }

        try
        {
            _dispatcher.Post(release);
            return;
        }
        catch (Exception exception)
        {
            NavigationLifetime.Report(exception);
        }

        try
        {
            release();
        }
        catch (Exception exception)
        {
            NavigationLifetime.Report(exception);
        }
    }

    private async Task ReleaseOnOwnerThreadAsync(
      List<NavigationElement> elements,
      CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_dispatcher.IsOnUiThread)
        {
            try
            {
                await _dispatcher.InvokeAsync(() => _release.ReleaseAll(elements))
                  .WaitAsync(cancellationToken)
                  .ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                // The dispatcher failed to run the work: the fallback still frees the screens.
                NavigationLifetime.Report(exception);
                _release.ReleaseAll(elements);
            }
        }
        else
        {
            _release.ReleaseAll(elements);
        }

        // The screens are started on the thread that owns them, but their asynchronous destroy hooks and the
        // scope disposal may still be running: this is the point the caller asked to wait for.
        await _release.Completion.WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    private bool MarkDisposed()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return false;
            }

            _disposed = true;
            return true;
        }
    }

    /// <summary>
    /// Detaches the nested stack from the screen that created it: the screen must not own a stack whose
    /// screens are being destroyed.
    /// </summary>
    private void DetachFromOwner() => _owner?.RemoveScope(this);

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);

    private async Task NavigateToCachedAsync<T>(object? parameter, CancellationToken cancellationToken = default)
      where T : IViewModel
    {
        await _mutations.WaitAsync(cancellationToken).ConfigureAwait(true);

        try
        {
            ThrowIfDisposed();

            await NavigateToCachedExclusiveAsync<T>(parameter, cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            _mutations.Release();
        }
    }

    private async Task NavigateToCachedExclusiveAsync<T>(object? parameter, CancellationToken cancellationToken)
      where T : IViewModel
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!await CanLeaveCurrentAsync(cancellationToken).ConfigureAwait(true))
        {
            return;
        }

        if (_cache.Find(typeof(T)) is not { } element)
        {
            element = Create(typeof(T), parameter, cached: true);
            _cache.Add(typeof(T), element);

            try
            {
                element.NotifyNavigatedTo();
                element.NotifyCreated();
                await element.NotifyCreatedAsync().ConfigureAwait(true);
            }
            catch
            {
                // A screen that failed to open must not stay cached: the next call would receive the same
                // half-created instance with a live scope, and nothing would ever destroy it.
                _ = _cache.Remove(typeof(T));

                await NavigationLifetime.DestroyElementAsync(element).ConfigureAwait(true);

                throw;
            }
        }

        if (ReferenceEquals(CurrentElement, element))
        {
            return;
        }

        // The screen is already in the history: destroy everything above it and return to it. Cached
        // screens are only paused, so the state of the section stays alive.
        var index = _stack.IndexOf(element);

        if (index >= 0)
        {
            while (_stack.Count > index + 1)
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

            _stack.Push(element);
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
        while (_stack.Pop() is { } element)
        {
            if (element.IsCached)
            {
                await element.PauseAsync().ConfigureAwait(true);
                continue;
            }

            await NavigationLifetime.ReleaseElementAsync(element).ConfigureAwait(true);
        }
    }

    private async Task RemoveTopAsync()
    {
        var element = _stack.Pop()!;

        if (element.IsCached)
        {
            await element.PauseAsync().ConfigureAwait(true);
            return;
        }

        await NavigationLifetime.ReleaseElementAsync(element).ConfigureAwait(true);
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
    /// Asks the current screen whether it may be left: a screen without <see cref="Keel.Abstractions.Models.INavigationGuard"/> always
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

    internal void ParentPaused() => CurrentElement?.Pause();

    internal Task ParentPausedAsync() => CurrentElement?.PauseAsync() ?? Task.CompletedTask;

    internal void ParentResumed() => CurrentElement?.Resume();
}

