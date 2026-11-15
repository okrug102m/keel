using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Model of the single view: the view follows the root stack of the application, and the shell it shows holds
/// the rail and the work area. Opening the first screen is the job of the application, so a direct link can pick
/// another one.
/// </summary>
public class WebRootViewModel : WindowViewModel
{
    /// <summary>Creates the model over the root stack of the application.</summary>
    /// <param name="navigationService">Root stack the view shows.</param>
    public WebRootViewModel(Keel.Abstractions.INavigationService navigationService)
        : base(navigationService)
    {
    }
}
