using Keel.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services;

/// <summary>
/// Screen stack. Every screen is resolved from its own service scope, which is disposed together with the
/// screen, so scoped dependencies live exactly as long as the screen.
/// </summary>
/// <remarks>
/// The synchronous <see cref="NavigateTo{T}(bool)"/> and <see cref="Back()"/> block on the asynchronous hooks:
/// a screen that awaits something handled by the UI thread has to be opened with
/// <see cref="NavigateToAsync{T}"/> or <see cref="BackAsync"/> instead.
/// </remarks>
public class NavigationService : INavigationService, IDisposable
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly Stack<NavigationElement> _stack = new(20);

    public NavigationService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
    }

    public event Action<IViewModel>? Navigated;

    public bool CanGoBack => _stack.Count > 1;

    private NavigationElement? Current => _stack.Count == 0 ? null : _stack.Peek();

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
        if (!saveHistory)
        {
            while (_stack.Count > 0)
            {
                await ReleaseCurrentElementAsync().ConfigureAwait(true);
            }
        }

        if (Current != null)
        {
            await Current.PauseAsync().ConfigureAwait(true);
        }

        cancellationToken.ThrowIfCancellationRequested();

        var element = NavigationElement.Create<T>(_scopeFactory.CreateScope(), parameter);
        _stack.Push(element);

        element.NotifyNavigatedTo();
        element.ViewModel.OnCreated();
        Navigated?.Invoke(element.ViewModel);

        await element.ViewModel.OnCreatedAsync(element.LifetimeToken).ConfigureAwait(true);
    }

    public void Back()
    {
        BackAsync(null).GetAwaiter().GetResult();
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

        await ReleaseCurrentElementAsync().ConfigureAwait(true);

        cancellationToken.ThrowIfCancellationRequested();

        var element = Current!;
        element.Resume();
        element.NotifyNavigatedBack(result);
        Navigated?.Invoke(element.ViewModel);
    }

    /// <summary>
    /// Destroys every screen on the stack. Called when the application shuts down.
    /// </summary>
    public void Dispose()
    {
        GC.SuppressFinalize(this);

        while (_stack.Count > 0)
        {
            var element = _stack.Pop();
            element.Pause();
            element.ViewModel.OnDestroy();
            element.ViewModel.OnDestroyAsync(element.LifetimeToken).GetAwaiter().GetResult();
            element.CancelLifetime();
            element.Scope.Dispose();
        }
    }

    private async Task ReleaseCurrentElementAsync()
    {
        var element = _stack.Pop();

        await element.PauseAsync().ConfigureAwait(true);
        element.ViewModel.OnDestroy();

        // The lifetime token is still alive here: the hook may still need it to finish.
        await element.ViewModel.OnDestroyAsync(element.LifetimeToken).ConfigureAwait(true);

        element.CancelLifetime();
        element.Scope.Dispose();
    }

    private sealed class NavigationElement : IDisposable
    {
        private readonly CancellationTokenSource _lifetime = new();
        private bool _paused;

        private NavigationElement(IServiceScope scope, IViewModel viewModel, object? parameter)
        {
            Scope = scope;
            ViewModel = viewModel;
            Parameter = parameter;
        }

        public IServiceScope Scope { get; }

        public IViewModel ViewModel { get; }

        public object? Parameter { get; }

        public CancellationToken LifetimeToken => _lifetime.Token;

        public static NavigationElement Create<T>(IServiceScope scope, object? parameter) where T : IViewModel
        {
            try
            {
                var viewModel = (IViewModel)scope.ServiceProvider.GetRequiredService(typeof(T));

                if (viewModel is IServiceProviderHost host)
                {
                    host.AttachServices(scope.ServiceProvider);
                }

                var element = new NavigationElement(scope, viewModel, parameter);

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

        public void Pause()
        {
            if (_paused)
            {
                return;
            }

            _paused = true;
            Fragments?.PauseAll();
            ViewModel.OnPause();

            if (ViewModel is INavigationAware aware)
            {
                aware.OnNavigatedFrom();
            }
        }

        public async Task PauseAsync()
        {
            if (_paused)
            {
                return;
            }

            Pause();
            await ViewModel.OnPauseAsync(LifetimeToken).ConfigureAwait(true);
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
        }

        public void CancelLifetime()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        public void Dispose() => CancelLifetime();

        private IFragmentService? Fragments => Scope.ServiceProvider.GetService<IFragmentService>();
    }
}
