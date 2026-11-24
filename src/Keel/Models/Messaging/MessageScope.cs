namespace Keel.Models.Messaging;

/// <summary>
/// Channel a message handler listens to: the one of its screen or the one of the whole application.
/// </summary>
public enum MessageScope
{
    /// <summary>
    /// The channel of the screen that owns the handler; it dies with the screen. This is the default.
    /// </summary>
    Screen,

    /// <summary>
    /// The channel of the application, which outlives every screen and reaches subscribers of other screens.
    /// </summary>
    Application,
}
