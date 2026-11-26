
namespace Keel.ViewModels;

/// <summary>
/// Base class for the root view model that mirrors the current screen.
/// </summary>
public abstract class WindowViewModel : ManagedObject, IWindowViewModel
{
    private IViewModel? _current;

    protected WindowViewModel(INavigationService navigationService)
    {
        NavigationService = navigationService ?? throw new ArgumentNullException(nameof(navigationService));

        // The shell may be created after the first screen: start from the screen the stack already shows.
        _current = NavigationService.Current;
        NavigationService.Navigated += NavigationServiceOnNavigated;
    }

    public INavigationService NavigationService { get; }

    public IViewModel? Current
    {
        get => _current;
        private set => SetProperty(ref _current, value);
    }

    public override void OnCreated()
    {
    }

    public override void OnDestroy()
    {
        NavigationService.Navigated -= NavigationServiceOnNavigated;
    }

    private void NavigationServiceOnNavigated(IViewModel viewModel)
    {
        Current = viewModel;
    }
}
