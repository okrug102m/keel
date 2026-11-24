namespace Keel.Models.Windows;

/// <summary>
/// Where a window appears when it is opened: over the owner, in the middle of the screen its owner is on, or
/// exactly where <see cref="Keel.Models.Windows.WindowOptions"/> and the saved state say.
/// </summary>
public enum WindowPlacement
{
    /// <summary>Centred over the owner window.</summary>
    CenterOwner,

    /// <summary>Centred on the working area of the screen the owner is on.</summary>
    CenterScreen,

    /// <summary>Left to the coordinates of the saved state; without one, over the owner.</summary>
    Manual,
}
