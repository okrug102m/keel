using Keel.Abstractions;
using Keel.Models;

namespace Keel.ViewModels;

/// <summary>Base class for the root view model that mirrors the current screen.</summary>
public abstract class WindowViewModel : ManagedObject, IWindowViewModel
{
    private IViewModel? current;

    protected WindowViewModel(INavigationService navigationService)
    {
        NavigationService = navigationService ?? throw new ArgumentNullException(nameof(navigationService));
        NavigationService.Navigated += NavigationServiceOnNavigated;
    }

    public INavigationService NavigationService { get; }

    public IViewModel? Current
    {
        get => current;
        private set => SetProperty(ref current, value);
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
