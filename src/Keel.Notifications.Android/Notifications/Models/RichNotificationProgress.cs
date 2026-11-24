namespace Keel.Notifications.Models;

/// <summary>
/// Progress bar of a rich notification: an upload, a download or a task of unknown duration.
/// </summary>
/// <remarks>
/// <see cref="Current"/> is clamped into <c>0..Max</c> before the bar is drawn, and an indeterminate bar hides
/// it entirely, so a value out of range never reaches the system.
/// </remarks>
/// <param name="Max">Upper bound of the bar; must be positive.</param>
/// <param name="Current">Filled part of the bar.</param>
/// <param name="Indeterminate">True for a bar of unknown length that ignores <see cref="Current"/>.</param>
public sealed record RichNotificationProgress(int Max, int Current = 0, bool Indeterminate = false);
