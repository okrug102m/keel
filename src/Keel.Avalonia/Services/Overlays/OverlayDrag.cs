using Avalonia;


namespace Keel.Services.Overlays;

/// <summary>
/// The pointer gesture that moves an overlay: the entry being dragged, the press point and the box it started
/// from. Kept apart from the host so the gesture has no reference to the visual tree.
/// </summary>
internal sealed class OverlayDrag
{
    private const double Threshold = 3;

    private OverlayEntry? _entry;
    private Point _start;
    private OverlayBox _startBox;
    private bool _moved;

    public OverlayEntry? Entry => _entry;

    public bool Moved => _moved;

    public void Begin(OverlayEntry entry, Point position, OverlayBox box)
    {
        _entry = entry;
        _start = position;
        _startBox = box;
        _moved = false;
    }

    /// <summary>
    /// Applies the pointer position. Returns <c>false</c> until the pointer leaves the threshold, so a click
    /// on the overlay is not a one-pixel move.
    /// </summary>
    public bool TryMove(Point position, out OverlayBox box)
    {
        box = default;

        if (_entry is null)
        {
            return false;
        }

        var deltaX = position.X - _start.X;
        var deltaY = position.Y - _start.Y;

        if (!_moved)
        {
            if (Math.Abs(deltaX) < Threshold && Math.Abs(deltaY) < Threshold)
            {
                return false;
            }

            _moved = true;
        }

        box = new OverlayBox(
          _startBox.X + deltaX,
          _startBox.Y + deltaY,
          _startBox.Width,
          _startBox.Height);

        return true;
    }

    /// <summary>Ends the gesture and reports the entry and whether the pointer actually moved it.</summary>
    public OverlayEntry? End(out bool moved)
    {
        var entry = _entry;
        moved = _moved;

        _entry = null;
        _moved = false;

        return entry;
    }

    public void Cancel()
    {
        _entry = null;
        _moved = false;
    }
}
