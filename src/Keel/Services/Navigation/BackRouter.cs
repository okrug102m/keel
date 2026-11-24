
namespace Keel.Services.Navigation;

/// <summary>
/// <see cref="Keel.Abstractions.Services.IBackRouter"/> over the overlay service and the navigation stack of the application.
/// </summary>
/// <remarks>
/// The overlay is checked first because it is drawn over everything: a dialog shown as an overlay closes
/// before the screen under it goes back. After that the navigation stack decides, and
/// <see cref="Keel.Abstractions.Services.INavigationService.TryGoBack"/> asks the nested stack of the current screen before its own
/// history.
/// </remarks>
public sealed class BackRouter : IBackRouter, IKeelDefault
{
    private readonly IOverlayService _overlays;
    private readonly INavigationService _navigation;

    /// <summary>
    /// Creates the router over the overlay service and the root navigation stack.
    /// </summary>
    /// <param name="overlays">Overlay service of the application.</param>
    /// <param name="navigation">Root stack of the application.</param>
    public BackRouter(IOverlayService overlays, INavigationService navigation)
    {
        ArgumentNullException.ThrowIfNull(overlays);
        ArgumentNullException.ThrowIfNull(navigation);

        _overlays = overlays;
        _navigation = navigation;
    }

    /// <inheritdoc />
    public bool GoBack()
    {
        if (_overlays.IsOpen)
        {
            _overlays.CloseTop();

            return true;
        }

        return _navigation.TryGoBack();
    }
}
