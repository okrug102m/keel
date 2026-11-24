
namespace Keel.Models.Overlays;

/// <summary>
/// Where an overlay sits inside <c>OverlayHost</c>: the overlays are a stack, and the placement only decides
/// the box each one occupies.
/// </summary>
public enum OverlayPlacement
{
    /// <summary>Centred in the host at the size its template asks for.</summary>
    Center,

    /// <summary>Aligned to the bottom edge, full width of the host.</summary>
    Bottom,

    /// <summary>Aligned to the right edge, full height of the host.</summary>
    Right,

    /// <summary>Aligned to the left edge, full height of the host.</summary>
    Left,

    /// <summary>
    /// The whole host on both axes, which is what a call, a player or a story needs; an explicit width or
    /// height still limits the box.
    /// </summary>
    Fill,

    /// <summary>Top-left corner, offset by <see cref="Keel.Models.Overlays.OverlayOptions.Inset"/>.</summary>
    TopLeft,

    /// <summary>Top-right corner, offset by <see cref="Keel.Models.Overlays.OverlayOptions.Inset"/>.</summary>
    TopRight,

    /// <summary>Bottom-left corner, offset by <see cref="Keel.Models.Overlays.OverlayOptions.Inset"/>.</summary>
    BottomLeft,

    /// <summary>Bottom-right corner, offset by <see cref="Keel.Models.Overlays.OverlayOptions.Inset"/>; the usual place of a PiP.</summary>
    BottomRight,
}
