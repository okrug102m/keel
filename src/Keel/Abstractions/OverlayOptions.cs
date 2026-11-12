namespace Keel.Abstractions;

/// <summary>
/// Everything an overlay needs: where it sits, whether it blocks the content under it and how it can be
/// dismissed. The look comes from the template the application provides.
/// </summary>
public sealed record OverlayOptions
{
    /// <summary>Edge of the host the overlay is aligned to.</summary>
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
}
