using System.ComponentModel;

namespace Keel.Abstractions;

/// <summary>
/// A view model of a reusable part, cached by type in <see cref="IFragmentService"/>.
/// </summary>
public interface IFragment : IManagedLifeTimeObject, INotifyPropertyChanged
{
}
