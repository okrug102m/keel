using System.ComponentModel;

namespace Keel.Abstractions
{
  /// <summary>Root view model that exposes the currently navigated screen.</summary>
  public interface IWindowViewModel : IInternalManagedObject, INotifyPropertyChanged
  {
    INavigationService NavigationService { get; }

    IViewModel? Current { get; }
  }
}
