using System.ComponentModel;

namespace Keel.Abstractions
{
  /// <summary>A view model that is cached by key in <see cref="IFragmentService"/>.</summary>
  public interface IFragment : IManagedLifeTimeObject, INotifyPropertyChanged
  {
  }
}
