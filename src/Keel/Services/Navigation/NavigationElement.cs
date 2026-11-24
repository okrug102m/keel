using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services.Navigation;

/// <summary>
/// One screen in a stack: its scope, the model instance, the navigation parameter and the lifecycle — pause,
/// resume and destroy together with the nested stacks and the fragments of the screen.
/// </summary>
internal sealed class NavigationElement : IDisposable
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
        return Create(scope, typeof(T), parameter, cached);
    }

    /// <summary>
    /// Same as the generic overload for a type known at run time — a route resolved from
    /// <see cref="Keel.Abstractions.Models.IRouteTable"/> — so both go through one lifetime and one scope.
    /// </summary>
    public static NavigationElement Create(IServiceScope scope, Type viewModelType, object? parameter, bool cached)
    {
        ArgumentNullException.ThrowIfNull(viewModelType);

        try
        {
            var viewModel = (IViewModel)scope.ServiceProvider.GetRequiredService(viewModelType);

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

    private IFragmentService? _fragments;
    private bool _fragmentsResolved;

    /// <summary>
    /// Parts of the screen, resolved once and kept: a scope the container has already disposed has none,
    /// which is the normal state during shutdown after the container is gone.
    /// </summary>
    private IFragmentService? Fragments
    {
        get
        {
            if (_fragmentsResolved)
            {
                return _fragments;
            }

            _fragmentsResolved = true;

            try
            {
                _fragments = Scope.ServiceProvider.GetService<IFragmentService>();
            }
            catch (ObjectDisposedException)
            {
                // The container is built: there will be no more pauses and resumes for this screen.
            }

            return _fragments;
        }
    }
}
