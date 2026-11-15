namespace Keel.Abstractions;

/// <summary>
/// What an application can do on the device it runs on; a screen asks for it instead of asking which platform
/// it was built for.
/// </summary>
/// <remarks>
/// The set is a declaration of the platform heads, not a guess of the view: a desktop application opens links
/// and shares nothing, a phone shares and asks for a photo. A view that needs a feature nobody declared keeps
/// it hidden, so a button that would do nothing is not drawn.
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
}
