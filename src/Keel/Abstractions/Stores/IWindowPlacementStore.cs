
namespace Keel.Abstractions.Stores;

/// <summary>
/// Keeps the size and the position of windows between runs. The platform layer passes the state to its own
/// window system, so the framework never decides where a screen is.
/// </summary>
public interface IWindowPlacementStore
{
    /// <summary>
    /// Returns the saved state of a window, or <c>null</c> when nothing was saved or the state cannot be read.
    /// </summary>
    /// <param name="id">Identity from <see cref="Keel.Models.Windows.WindowOptions.Id"/>.</param>
    WindowPlacementState? TryGet(string id);

    /// <summary>
    /// Stores the state of a window. A store that cannot write (a read-only or missing folder) stays silent:
    /// losing a window position is not worth an exception.
    /// </summary>
    /// <param name="id">Identity from <see cref="Keel.Models.Windows.WindowOptions.Id"/>.</param>
    /// <param name="state">Size and position to keep.</param>
    void Save(string id, WindowPlacementState state);
}
