using System.ComponentModel;

namespace FragmentManager.Abstractions
{
  /// <summary>Root view model that exposes the currently navigated screen.</summary>
  public interface IWindowViewModel : IInternalManagedObject, INotifyPropertyChanged
  {
    INavigationService NavigationService { get; }

    IViewModel? Current { get; }
  }
}
