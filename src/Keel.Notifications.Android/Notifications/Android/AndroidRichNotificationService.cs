using Android.Content;

using Keel.Notifications.Models;
using Keel.Notifications.Services;

namespace Keel.Notifications.Android;

/// <summary>
/// <see cref="IRichNotificationService"/> of an Android application: the channels, the conversation layout,
/// the buttons, the inline reply, the progress bar and the full-screen intent over
/// <c>NotificationCompat</c>.
/// </summary>
/// <remarks>
/// <para>
/// The service is bound to the running activity, because every intent it builds returns to that activity and
/// the reply receiver belongs to it. Register it from <c>ConfigureServices</c> after
/// <c>AddKeelAndroid</c> with <c>AddKeelRichNotifications</c>, and pass the same activity to both.
/// </para>
/// <para>
/// A tap on the notification or on a button carries the extras of
/// <see cref="Keel.Abstractions.Services.INotificationService"/>: the activity hands the intent to
/// <c>AndroidNotificationService.HandleIntent</c> and the payload arrives through <c>TakeActivation</c> or
/// <c>Activated</c>, exactly as a plain notification does. <see cref="HandleIntent"/> of this class reads the
/// button of that same intent and raises <see cref="ActionInvoked"/>. The reply never opens the activity: it
/// arrives as a broadcast and raises <see cref="ReplyReceived"/>.
/// </para>
/// <para>
/// Android 13 asks for <c>POST_NOTIFICATIONS</c> and Android 14 grants <c>USE_FULL_SCREEN_INTENT</c> to a
/// calling or alarm application only; the manifest section of the README lists both, and a channel is never
/// lowered after the user has seen it.
/// </para>
/// </remarks>
public sealed class AndroidRichNotificationService : IRichNotificationService, IDisposable
{
    private readonly AndroidNotificationPresenter _presenter;
    private readonly RichNotificationService _service;
    private bool _disposed;

    /// <summary>
    /// Creates the service over the running activity.
    /// </summary>
    /// <param name="activity">Activity every notification of this service returns to.</param>
    public AndroidRichNotificationService(Activity activity)
    {
        ArgumentNullException.ThrowIfNull(activity);

        _presenter = new AndroidNotificationPresenter(activity);
        _service = new RichNotificationService(_presenter);
        _presenter.ReplyReceived += (_, args) => _service.RaiseReply(args);
    }

    /// <inheritdoc />
    public event EventHandler<RichNotificationActionEvent>? ActionInvoked
    {
        add => _service.ActionInvoked += value;
        remove => _service.ActionInvoked -= value;
    }

    /// <inheritdoc />
    public event EventHandler<RichNotificationReplyEvent>? ReplyReceived
    {
        add => _service.ReplyReceived += value;
        remove => _service.ReplyReceived -= value;
    }

    /// <inheritdoc />
    public Task ShowAsync(RichNotification notification, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        return _service.ShowAsync(notification, cancellationToken);
    }

    /// <inheritdoc />
    public Task CancelAsync(string id, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        return _service.CancelAsync(id, cancellationToken);
    }

    /// <inheritdoc />
    public Task CancelAllAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        return _service.CancelAllAsync(cancellationToken);
    }

    /// <summary>
    /// Reads the button a launch or a resume came from; the activity calls it from <c>OnCreate</c> and
    /// <c>OnNewIntent</c>, next to <c>AndroidNotificationService.HandleIntent</c>.
    /// </summary>
    /// <param name="intent">Intent the activity received.</param>
    /// <returns><c>true</c> when the intent carried a tap on a button of a rich notification.</returns>
    public bool HandleIntent(Intent? intent)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (intent?.GetStringExtra(NotificationRoute.Action) is not { } action)
        {
            return false;
        }

        var args = new RichNotificationActionEvent(
          intent.GetStringExtra(NotificationRoute.Notification) ?? string.Empty,
          action,
          intent.GetStringExtra(NotificationRoute.ActionPayload),
          intent.GetStringExtra(NotificationRoute.Payload));

        _service.RaiseAction(args);

        return true;
    }

    /// <summary>
    /// Unregisters the receiver of the inline reply; the container calls it when the application ends.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _presenter.Dispose();
    }
}
