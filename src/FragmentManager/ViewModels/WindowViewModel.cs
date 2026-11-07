using System;
using FragmentManager.Abstractions;
using FragmentManager.Models;

namespace FragmentManager.ViewModels
{
  /// <summary>Base class for the root view model that mirrors the current screen.</summary>
  public abstract class WindowViewModel : BindableBase, IWindowViewModel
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

    public virtual void OnCreated()
    {
    }

    public virtual void OnDestroy()
    {
      NavigationService.Navigated -= NavigationServiceOnNavigated;
    }

    private void NavigationServiceOnNavigated(IViewModel viewModel)
    {
      Current = viewModel;
    }
  }
}
