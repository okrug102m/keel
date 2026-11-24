using System.ComponentModel;


namespace Keel.Abstractions.Models;

/// <summary>
/// A screen-level view model managed by <see cref="Keel.Abstractions.Services.INavigationService"/>.
/// </summary>
public interface IViewModel : IManagedLifetimeObject, INotifyPropertyChanged
{
}
