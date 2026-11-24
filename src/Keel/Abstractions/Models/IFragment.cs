using System.ComponentModel;


namespace Keel.Abstractions.Models;

/// <summary>
/// A view model of a reusable part, cached in the scope that shows it.
/// </summary>
public interface IFragment : IManagedLifetimeObject, INotifyPropertyChanged
{
}
