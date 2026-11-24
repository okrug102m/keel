namespace Keel.Services.Overlays;

/// <summary>
/// Box an overlay occupies inside its host, in host coordinates.
/// </summary>
/// <param name="X">Distance from the left edge of the host.</param>
/// <param name="Y">Distance from the top edge of the host.</param>
/// <param name="Width">Width of the box.</param>
/// <param name="Height">Height of the box.</param>
internal readonly record struct OverlayBox(double X, double Y, double Width, double Height);
