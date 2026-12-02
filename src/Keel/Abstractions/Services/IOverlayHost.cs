namespace Keel.Abstractions.Services;

/// <summary>
/// Object that draws the overlays of an application: the platform control that holds the layers, for
/// example <c>OverlayHost</c>.
/// </summary>
/// <remarks>
/// The service owns the stack and the view models; the host owns only the visual tree. Content and the
/// platform type stay <see cref="object"/> here, so the core does not reference Avalonia and the service never
/// inspects a platform object. A host that cannot draw a content of the requested type throws
/// <see cref="ArgumentException"/> instead of silently ignoring the call.
/// </remarks>
public interface IOverlayHost
{
    /// <summary>
    /// Adds <paramref name="content"/> on top of the layers already shown.
    /// </summary>
    /// <param name="content">View of the overlay, created by the platform view factory.</param>
    /// <param name="options">Placement, size and dismissal flags.</param>
    /// <param name="close">Action that reports that the user dismissed the layer.</param>
    void Show(object content, OverlayOptions options, Action close);

    /// <summary>
    /// Applies new parameters to an open layer without recreating its view.
    /// </summary>
    /// <param name="content">Content that was passed to <see cref="Show"/>.</param>
    /// <param name="options">New placement, size and dismissal flags.</param>
    /// <returns><c>true</c> when the layer is open and the parameters were applied.</returns>
    bool Update(object content, OverlayOptions options);

    /// <summary>
    /// Removes an open layer; a content that is not open is ignored.
    /// </summary>
    /// <param name="content">Content that was passed to <see cref="Show"/>.</param>
    void Hide(object content);
}
