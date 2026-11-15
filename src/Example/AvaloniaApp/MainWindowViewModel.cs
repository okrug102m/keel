using Keel.ViewModels;

namespace AvaloniaApp;

/// <summary>
/// Model of the window: the window follows the root stack, and the shell it shows holds the rail and the work
/// area. Opening the first screen is the job of the application, so the smoke run can pick another one.
/// </summary>
public class MainWindowViewModel : WindowViewModel
{
    /// <summary>Creates the model over the root stack of the window.</summary>
    /// <param name="navigationService">Root stack the window shows.</param>
    public MainWindowViewModel(Keel.Abstractions.INavigationService navigationService)
        : base(navigationService)
    {
    }
}
