using System.ComponentModel;

namespace FragmentManager.Abstractions
{
  /// <summary>A screen-level view model managed by <see cref="INavigationService"/>.</summary>
  public interface IViewModel : IManagedLifeTimeObject, INotifyPropertyChanged
  {
  }
}
