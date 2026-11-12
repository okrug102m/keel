namespace Keel.Abstractions;

/// <summary>
/// Where an overlay sits inside <c>OverlayHost</c>: the overlays are a stack, and the placement only decides
/// the edge each one is aligned to.
/// </summary>
public enum OverlayPlacement
{
    /// <summary>Centred in the host.</summary>
    Center,

    /// <summary>Aligned to the bottom edge, full width of the host.</summary>
    Bottom,

    /// <summary>Aligned to the right edge, full height of the host.</summary>
    Right,

    /// <summary>Aligned to the left edge, full height of the host.</summary>
    Left,
}
