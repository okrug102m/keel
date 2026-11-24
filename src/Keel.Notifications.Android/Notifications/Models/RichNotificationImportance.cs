namespace Keel.Notifications.Models;

/// <summary>
/// Importance of a notification channel: how loudly Android shows what arrives on it.
/// </summary>
/// <remarks>
/// The numbers are the ones of <c>NotificationManager.Importance</c>, so the order of the members is also the
/// order the package uses to refuse a downgrade: an existing channel never gets a lower importance, because
/// Android ignores such a request and keeps what the user chose.
/// </remarks>
public enum RichNotificationImportance
{
    /// <summary>Nothing is shown: no icon, no sound, no vibration.</summary>
    None = 0,

    /// <summary>No sound and no icon in the status bar.</summary>
    Minimum = 1,

    /// <summary>No sound, below the status bar.</summary>
    Low = 2,

    /// <summary>Sound, shown in the status bar; the default of a channel.</summary>
    Default = 3,

    /// <summary>Sound, and the notification appears as a heads-up banner.</summary>
    High = 4,

    /// <summary>Sound, a heads-up banner and the loudest of the settings the user allows.</summary>
    Maximum = 5,
}
