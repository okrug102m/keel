using System.Runtime.CompilerServices;
using Keel.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services;

/// <summary>
/// Screen stack. Every screen is resolved from its own service scope, which is disposed together with the
/// screen, so scoped dependencies live exactly as long as the screen.
/// </summary>
/// <remarks>
/// <para>
/// The synchronous <see cref="NavigateTo{T}(bool)"/> and <see cref="Back()"/> block on the asynchronous hooks:
/// a screen that awaits something handled by the UI thread has to be opened with
/// <see cref="NavigateToAsync{T}"/> or <see cref="BackAsync"/> instead.
/// </para>
/// <para>
/// One instance is the root stack of the application; <see cref="CreateScope"/> builds another one over the
/// same container and ties it to the screen that asked for it. Cached screens live in the stack while they are
/// in use and outlive the history: leaving them only pauses them.
/// </para>
/// </remarks>
public class NavigationService : INavigationService, IDisposable
{
    // Один экземпляр не может принадлежать двум стекам или кэшам: ключ слабый, поэтому таблица не держит
    // экран живым, а значение говорит, кто им владеет.
    private static readonly ConditionalWeakTable<IViewModel, NavigationService> Owners = new();
    private static readonly object OwnerGate = new();

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly NavigationElement? _owner;
    private readonly List<NavigationElement> _history = [];
    private readonly Dictionary<Type, NavigationElement> _cache = [];

    public NavigationService(IServiceScopeFactory scopeFactory)
      : this(scopeFactory, null)
    {
    }

    private NavigationService(IServiceScopeFactory scopeFactory, NavigationElement? owner)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _owner = owner;
    }

    public event Action<IViewModel>? Navigated;

    public bool CanGoBack => _history.Count > 1;

    public IViewModel? Current => CurrentElement?.ViewModel;

    public IReadOnlyList<object> Cached => [.. _cache.Values.Select(element => (object)element.ViewModel)];

    private NavigationElement? CurrentElement => _history.Count == 0 ? null : _history[^1];

    public INavigationService CreateScope()
    {
        var scope = new NavigationService(_scopeFactory, CurrentElement);
        CurrentElement?.AddScope(scope);

        return scope;
    }

    public void NavigateTo<T>(bool saveHistory = false) where T : IViewModel
    {
        NavigateToAsync<T>(null, saveHistory).GetAwaiter().GetResult();
    }

    public void NavigateTo<T>(object? parameter, bool saveHistory = false) where T : IViewModel
    {
        NavigateToAsync<T>(parameter, saveHistory).GetAwaiter().GetResult();
    }

    public async Task NavigateToAsync<T>(
      object? parameter = null,
      bool saveHistory = false,
      CancellationToken cancellationToken = default) where T : IViewModel
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!saveHistory)
        {
            await ClearHistoryAsync().ConfigureAwait(true);
        }

        var previous = CurrentElement;
        var wasPaused = previous?.IsPaused == true;

        if (previous != null)
        {
            await previous.PauseAsync().ConfigureAwait(true);
        }

        // Only resume the screen we paused ourselves: a screen that was already paused belongs to an
        // older navigation and must stay paused if this one fails.
        var pausedByUs = previous != null && !wasPaused;
        NavigationElement? element = null;

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            element = Create<T>(parameter, cached: false);
            _history.Add(element);

            element.NotifyNavigatedTo();
            element.ViewModel.OnCreated();
            Navigated?.Invoke(element.ViewModel);

            await element.ViewModel.OnCreatedAsync(element.LifetimeToken).ConfigureAwait(true);
        }
        catch
        {
            // A half-created screen must not stay on the stack with a live scope.
            if (element != null)
            {
                if (_history.Count > 0 && ReferenceEquals(_history[^1], element))
                {
                    _history.RemoveAt(_history.Count - 1);
                }

                await DestroyElementAsync(element).ConfigureAwait(true);
            }

            if (pausedByUs && previous != null)
            {
                previous.Resume();
                Navigated?.Invoke(previous.ViewModel);
            }

            throw;
        }
    }

    public void NavigateToCached<T>(object? parameter = null) where T : IViewModel
    {
        NavigateToCachedAsync<T>(parameter).GetAwaiter().GetResult();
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
        BackAsync(null).GetAwaiter().GetResult();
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
        BackAsync(result).GetAwaiter().GetResult();
    }

    public async Task BackAsync(object? result = null, CancellationToken cancellationToken = default)
    {
        if (!CanGoBack)
        {
            throw new InvalidOperationException("There is no previous screen in the navigation history.");
        }

        // Cancellation must not destroy the screen the caller is still looking at.
        cancellationToken.ThrowIfCancellationRequested();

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
            try
            {
                // The screen scope may already be disposed by the container; do not touch it from
                // shutdown code, and never let one bad OnDestroy abort the rest of the shutdown.
                element.Pause();
                element.ViewModel.OnDestroy();
                element.ViewModel.OnDestroyAsync(element.LifetimeToken).GetAwaiter().GetResult();
            }
            catch
            {
                // Shutdown must continue for the remaining screens.
            }
            finally
            {
                element.CancelLifetime();
                element.DisposeScopes();
                element.Scope.Dispose();
                Release(element);
            }
        }
    }

    private async Task NavigateToCachedAsync<T>(object? parameter, CancellationToken cancellationToken = default)
      where T : IViewModel
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_cache.TryGetValue(typeof(T), out var element))
        {
            element = Create<T>(parameter, cached: true);
            _cache.Add(typeof(T), element);

            element.NotifyNavigatedTo();
            element.ViewModel.OnCreated();
            await element.ViewModel.OnCreatedAsync(element.LifetimeToken).ConfigureAwait(true);
        }

        if (ReferenceEquals(CurrentElement, element))
        {
            return;
        }

        // Экран уже в истории: уничтожаем всё, что выше него, и возвращаемся к нему. Кэшированные
        // экраны при этом только паузятся, поэтому состояние раздела остаётся живым.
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
    /// history.
    /// </summary>
    private static void DestroyCached(NavigationElement element)
    {
        try
        {
            element.Pause();
            element.ViewModel.OnDestroy();
            element.ViewModel.OnDestroyAsync(element.LifetimeToken).GetAwaiter().GetResult();
        }
        finally
        {
            element.CancelLifetime();
            element.DisposeScopes();
            element.Scope.Dispose();
            Release(element);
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

    private NavigationElement Create<T>(object? parameter, bool cached) where T : IViewModel
    {
        var element = NavigationElement.Create<T>(_scopeFactory.CreateScope(), parameter, cached);
        Claim(element);

        return element;
    }

    /// <summary>
    /// Records the owner of the screen instance and refuses a second owner: the same screen in two stacks or
    /// caches would receive two lifecycles.
    /// </summary>
    private void Claim(NavigationElement element)
    {
        lock (OwnerGate)
        {
            if (Owners.TryGetValue(element.ViewModel, out var owner) && !ReferenceEquals(owner, this))
            {
                element.Scope.Dispose();

                throw new InvalidOperationException(
                  $"Screen '{element.ViewModel.GetType().Name}' already belongs to another navigation stack.");
            }

            Owners.AddOrUpdate(element.ViewModel, this);
        }
    }

    private static void Release(NavigationElement element)
    {
        lock (OwnerGate)
        {
            Owners.Remove(element.ViewModel);
        }
    }

    private sealed class NavigationElement : IDisposable
    {
        private readonly CancellationTokenSource _lifetime = new();
        private readonly List<NavigationService> _scopes = [];
        private bool _paused;

        private NavigationElement(IServiceScope scope, IViewModel viewModel, object? parameter, bool cached)
        {
            Scope = scope;
            ViewModel = viewModel;
            Parameter = parameter;
            IsCached = cached;
        }

        public IServiceScope Scope { get; }

        public IViewModel ViewModel { get; }

        public object? Parameter { get; }

        public bool IsCached { get; }

        public CancellationToken LifetimeToken => _lifetime.Token;

        public bool IsPaused => _paused;

        public static NavigationElement Create<T>(IServiceScope scope, object? parameter, bool cached)
          where T : IViewModel
        {
            try
            {
                var viewModel = (IViewModel)scope.ServiceProvider.GetRequiredService(typeof(T));

                if (viewModel is IServiceProviderHost host)
                {
                    host.AttachServices(scope.ServiceProvider);
                }

                var element = new NavigationElement(scope, viewModel, parameter, cached);

                if (viewModel is ILifetimeHost lifetimeHost)
                {
                    lifetimeHost.AttachLifetime(element.LifetimeToken);
                }

                return element;
            }
            catch
            {
                scope.Dispose();
                throw;
            }
        }

        public void AddScope(NavigationService scope) => _scopes.Add(scope);

        public void RemoveScope(NavigationService scope) => _scopes.Remove(scope);

        /// <summary>
        /// Destroys the stacks created from this screen: the nested work area has no life of its own once the
        /// screen that owns it is gone.
        /// </summary>
        public void DisposeScopes()
        {
            foreach (var scope in _scopes.ToArray())
            {
                scope.Dispose();
            }

            _scopes.Clear();
        }

        public void NotifyNavigatedTo()
        {
            if (ViewModel is INavigationAware aware)
            {
                aware.OnNavigatedTo(Parameter);
            }
        }

        public void NotifyNavigatedBack(object? result)
        {
            if (ViewModel is INavigationAware aware)
            {
                aware.OnNavigatedBack(result);
            }
        }

        /// <summary>
        /// Goes back in the stacks created from this screen, the most recent one first: the work area of the
        /// screen the user is looking at is closer than the history around that screen.
        /// </summary>
        /// <returns><c>true</c> when a nested stack closed a screen.</returns>
        public bool TryGoBackInScopes()
        {
            var scopes = _scopes.ToArray();

            for (var index = scopes.Length - 1; index >= 0; index--)
            {
                if (scopes[index].TryGoBack())
                {
                    return true;
                }
            }

            return false;
        }

        public void Pause()
        {
            if (_paused)
            {
                return;
            }

            MarkPaused();

            foreach (var scope in _scopes.ToArray())
            {
                scope.ParentPaused();
            }
        }

        public async Task PauseAsync()
        {
            if (_paused)
            {
                return;
            }

            MarkPaused();
            await ViewModel.OnPauseAsync(LifetimeToken).ConfigureAwait(true);

            foreach (var scope in _scopes.ToArray())
            {
                await scope.ParentPausedAsync().ConfigureAwait(true);
            }
        }

        public void Resume()
        {
            if (!_paused)
            {
                return;
            }

            _paused = false;
            ViewModel.OnResume();
            Fragments?.ResumeAll();

            foreach (var scope in _scopes.ToArray())
            {
                scope.ParentResumed();
            }
        }

        public void CancelLifetime()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        public void Dispose() => CancelLifetime();

        private void MarkPaused()
        {
            _paused = true;
            Fragments?.PauseAll();
            ViewModel.OnPause();

            if (ViewModel is INavigationAware aware)
            {
                aware.OnNavigatedFrom();
            }
        }

        private IFragmentService? Fragments => Scope.ServiceProvider.GetService<IFragmentService>();
    }

    private void ParentPaused() => CurrentElement?.Pause();

    private Task ParentPausedAsync() => CurrentElement?.PauseAsync() ?? Task.CompletedTask;

    private void ParentResumed() => CurrentElement?.Resume();
}
