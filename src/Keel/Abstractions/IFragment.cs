using System.ComponentModel;

namespace Keel.Abstractions;

/// <summary>
/// A view model of a reusable part, cached in the scope that shows it.
/// </summary>
public interface IFragment : IManagedLifeTimeObject, INotifyPropertyChanged
{
}
