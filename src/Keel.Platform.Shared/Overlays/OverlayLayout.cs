using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// Box an overlay occupies inside its host, in host coordinates.
/// </summary>
/// <param name="X">Distance from the left edge of the host.</param>
/// <param name="Y">Distance from the top edge of the host.</param>
/// <param name="Width">Width of the box.</param>
/// <param name="Height">Height of the box.</param>
internal readonly record struct OverlayBox(double X, double Y, double Width, double Height);

/// <summary>
/// Part of the host a notch, a punch hole or a system bar covers. Zero means no safe area at all, which is
/// the ordinary desktop case.
/// </summary>
internal readonly record struct SafeArea(double Left, double Top, double Right, double Bottom);

/// <summary>
/// Places an overlay inside its host.
/// </summary>
/// <remarks>
/// Both packages compile this file, so the WPF host and the Avalonia host cannot disagree about where an
/// overlay goes. Nothing here knows a UI type: the hosts translate the result into their own rectangle.
/// </remarks>
internal static class OverlayLayout
{
    /// <summary>
    /// Computes the box of one overlay.
    /// </summary>
    /// <param name="placement">Edge or corner the overlay is anchored to.</param>
    /// <param name="hostWidth">Width of the host.</param>
    /// <param name="hostHeight">Height of the host.</param>
    /// <param name="safe">Safe area of the screen, already zeroed when the overlay ignores it.</param>
    /// <param name="inset">Distance from the edge for the anchored placements.</param>
    /// <param name="desiredWidth">Width the view asks for.</param>
    /// <param name="desiredHeight">Height the view asks for.</param>
    /// <param name="width">Explicit width from the options, or <c>null</c>.</param>
    /// <param name="height">Explicit height from the options, or <c>null</c>.</param>
    /// <param name="dragged">Box the user dragged the overlay to, or <c>null</c> before the first drag.</param>
    /// <returns>The box the host arranges the overlay into.</returns>
    public static OverlayBox Place(
      OverlayPlacement placement,
      double hostWidth,
      double hostHeight,
      SafeArea safe,
      double inset,
      double desiredWidth,
      double desiredHeight,
      double? width,
      double? height,
      OverlayBox? dragged)
    {
        var left = safe.Left;
        var top = safe.Top;
        var right = Math.Max(left, hostWidth - safe.Right);
        var bottom = Math.Max(top, hostHeight - safe.Bottom);
        var areaWidth = right - left;
        var areaHeight = bottom - top;

        var stretchesWidth = placement is OverlayPlacement.Fill or OverlayPlacement.Bottom;
        var stretchesHeight = placement is OverlayPlacement.Fill or OverlayPlacement.Left or OverlayPlacement.Right;

        var boxWidth = Math.Max(0, Math.Min(width ?? (stretchesWidth ? areaWidth : desiredWidth), areaWidth));
        var boxHeight = Math.Max(0, Math.Min(height ?? (stretchesHeight ? areaHeight : desiredHeight), areaHeight));

        if (dragged is { } draggedBox)
        {
            var draggedWidth = Math.Max(0, Math.Min(draggedBox.Width, areaWidth));
            var draggedHeight = Math.Max(0, Math.Min(draggedBox.Height, areaHeight));

            return new OverlayBox(
              Clamp(draggedBox.X, left, right - draggedWidth),
              Clamp(draggedBox.Y, top, bottom - draggedHeight),
              draggedWidth,
              draggedHeight);
        }

        var x = placement switch
        {
            OverlayPlacement.TopLeft or OverlayPlacement.BottomLeft => left + inset,
            OverlayPlacement.TopRight or OverlayPlacement.BottomRight => right - inset - boxWidth,
            OverlayPlacement.Right => right - inset - boxWidth,
            OverlayPlacement.Left => left + inset,
            OverlayPlacement.Center => left + ((areaWidth - boxWidth) / 2),
            _ => left,
        };

        var y = placement switch
        {
            OverlayPlacement.TopLeft or OverlayPlacement.TopRight => top + inset,
            OverlayPlacement.BottomLeft or OverlayPlacement.BottomRight => bottom - inset - boxHeight,
            OverlayPlacement.Bottom => bottom - inset - boxHeight,
            OverlayPlacement.Center => top + ((areaHeight - boxHeight) / 2),
            _ => top,
        };

        return new OverlayBox(
          Clamp(x, left, right - boxWidth),
          Clamp(y, top, bottom - boxHeight),
          boxWidth,
          boxHeight);
    }

    /// <summary>
    /// True when the placement is anchored to one of the four corners, which is what decides the snap target.
    /// </summary>
    /// <param name="placement">Placement to test.</param>
    /// <returns><c>true</c> for the four corner placements.</returns>
    public static bool IsCorner(OverlayPlacement placement)
    {
        return placement is OverlayPlacement.TopLeft
          or OverlayPlacement.TopRight
          or OverlayPlacement.BottomLeft
          or OverlayPlacement.BottomRight;
    }

    /// <summary>
    /// Corner closest to the centre of <paramref name="box"/>, which the overlay snaps to when released.
    /// </summary>
    /// <param name="box">Box the overlay was dragged to.</param>
    /// <param name="hostWidth">Width of the host.</param>
    /// <param name="hostHeight">Height of the host.</param>
    /// <returns>The nearest of the four corners.</returns>
    public static OverlayPlacement NearestCorner(OverlayBox box, double hostWidth, double hostHeight)
    {
        var left = box.X + (box.Width / 2) < hostWidth / 2;
        var top = box.Y + (box.Height / 2) < hostHeight / 2;

        return (left, top) switch
        {
            (true, true) => OverlayPlacement.TopLeft,
            (true, false) => OverlayPlacement.BottomLeft,
            (false, true) => OverlayPlacement.TopRight,
            _ => OverlayPlacement.BottomRight,
        };
    }

    private static double Clamp(double value, double min, double max)
    {
        return max < min ? min : Math.Clamp(value, min, max);
    }
}
