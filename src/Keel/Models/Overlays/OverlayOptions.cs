
namespace Keel.Models.Overlays;

/// <summary>
/// Everything an overlay needs: where it sits, whether it blocks the content under it and how it can be
/// dismissed. The look comes from the template the application provides.
/// </summary>
public sealed record OverlayOptions
{
    /// <summary>Default distance between an overlay anchored to a corner and the edge of the host.</summary>
    public const double DefaultInset = 12;

    /// <summary>Edge or corner of the host the overlay is anchored to.</summary>
    public OverlayPlacement Placement { get; init; } = OverlayPlacement.Center;

    /// <summary>
    /// When true the content under the overlay does not receive input.
    /// </summary>
    public bool Modal { get; init; } = true;

    /// <summary>
    /// When true Escape closes the overlay, even when the focus is inside a text field of the overlay.
    /// </summary>
    public bool CloseOnEscape { get; init; } = true;

    /// <summary>
    /// When true a press outside the overlay closes it.
    /// </summary>
    public bool CloseOnClickOutside { get; init; }

    /// <summary>Width of the overlay, or <c>null</c> for the size its template asks for.</summary>
    public double? Width { get; init; }

    /// <summary>Height of the overlay, or <c>null</c> for the size its template asks for.</summary>
    public double? Height { get; init; }

    /// <summary>
    /// Distance from the edge of the host for the placements that are anchored to a corner; ignored by
    /// <see cref="Keel.Models.Overlays.OverlayPlacement.Fill"/> and <see cref="Keel.Models.Overlays.OverlayPlacement.Center"/>.
    /// </summary>
    public double Inset { get; init; } = DefaultInset;

    /// <summary>
    /// When true the overlay can be dragged with a mouse or a finger, stays inside the host and snaps to the
    /// nearest corner when released.
    /// </summary>
    public bool Draggable { get; init; }

    /// <summary>
    /// When true the overlay stays above the ones opened later, which is what a picture-in-picture window
    /// needs while other screens open over it.
    /// </summary>
    public bool TopMost { get; init; }

    /// <summary>
    /// When true the safe area of the screen — a notch or a system bar — is ignored. By default the overlay
    /// keeps clear of it, so a notch does not cover a corner overlay.
    /// </summary>
    public bool IgnoreSafeArea { get; init; }
}
