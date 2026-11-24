

namespace Keel.Models.Platform;

/// <summary>
/// What an application can do on the device it runs on; a screen asks for it instead of asking which platform
/// it was built for.
/// </summary>
/// <remarks>
/// <para>
/// The set is a declaration of the platform heads, not a guess of the view: a desktop application opens links
/// and shares nothing, a phone shares and asks for a photo. A view that needs a feature nobody declared keeps
/// it hidden, so a button that would do nothing is not drawn.
/// </para>
/// <para>
/// The same values name what <see cref="Keel.Abstractions.Services.IPermissionService"/> asks the user for, and the two questions stay
/// apart: a declaration answers what the build can do, a permission answers what the user allows.
/// <see cref="Microphone"/> and <see cref="Camera"/> are request targets as much as declarations — an
/// application whose own screen uses the recorder or the camera asks for them even when the head declares no
/// framework action behind them, because the request is about the device, not about a Keel control.
/// </para>
/// </remarks>
[Flags]
public enum Capability
{
    /// <summary>Nothing beyond the view system itself.</summary>
    None = 0,

    /// <summary>Opens a link in the browser or in the application the system prefers.</summary>
    OpenLink = 1 << 0,

    /// <summary>Hands a text or a file to another application.</summary>
    Share = 1 << 1,

    /// <summary>Reads and writes the system clipboard.</summary>
    Clipboard = 1 << 2,

    /// <summary>Posts a notification the system shows outside the application.</summary>
    Notifications = 1 << 3,

    /// <summary>Asks the user for a file.</summary>
    PickFiles = 1 << 4,

    /// <summary>Takes a picture with the camera of the device.</summary>
    TakePhoto = 1 << 5,

    /// <summary>Records sound with the microphone of the device.</summary>
    Microphone = 1 << 6,

    /// <summary>Reads the camera of the device, for a video call as much as for a photo.</summary>
    Camera = 1 << 7,
}
