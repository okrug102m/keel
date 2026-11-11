using Keel.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services;

/// <summary>
/// Screen stack. Every screen is resolved from its own service scope, which is disposed together
/// with the screen, so scoped dependencies live exactly as long as the screen.
/// </summary>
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
        if (!saveHistory)
        {
            while (_stack.Count > 0)
            {
                ReleaseCurrentElement();
            }
        }

        Current?.Pause();

        var element = NavigationElement.Create<T>(_scopeFactory.CreateScope());
        _stack.Push(element);
        element.ViewModel.OnCreated();
        Navigated?.Invoke(element.ViewModel);
    }

    public void Back()
    {
        if (!CanGoBack)
        {
            throw new InvalidOperationException("There is no previous screen in the navigation history.");
        }

        ReleaseCurrentElement();

        var element = Current!;
        element.Resume();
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
            element.Scope.Dispose();
        }
    }

    private void ReleaseCurrentElement()
    {
        var element = _stack.Pop();
        element.Pause();
        element.ViewModel.OnDestroy();
        element.Scope.Dispose();
    }

    private sealed class NavigationElement
    {
        private bool _paused;

        private NavigationElement(IServiceScope scope, IViewModel viewModel)
        {
            Scope = scope;
            ViewModel = viewModel;
        }

        public IServiceScope Scope { get; }

        public IViewModel ViewModel { get; }

        public static NavigationElement Create<T>(IServiceScope scope) where T : IViewModel
        {
            try
            {
                var viewModel = (IViewModel)scope.ServiceProvider.GetRequiredService(typeof(T));

                if (viewModel is IServiceProviderHost host)
                {
                    host.AttachServices(scope.ServiceProvider);
                }

                return new NavigationElement(scope, viewModel);
            }
            catch
            {
                scope.Dispose();
                throw;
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

        private IFragmentService? Fragments => Scope.ServiceProvider.GetService<IFragmentService>();
    }
}
