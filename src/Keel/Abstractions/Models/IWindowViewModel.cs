using System.ComponentModel;


namespace Keel.Abstractions.Models;

/// <summary>
/// Root view model that exposes the currently navigated screen.
/// </summary>
public interface IWindowViewModel : IManagedObject, INotifyPropertyChanged
{
    INavigationService NavigationService { get; }

    IViewModel? Current { get; }
}
