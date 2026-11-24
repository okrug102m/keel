using Android.Content;
using Keel.Abstractions.Services;

using Keel.Models.Sessions;

using Keel.Services.Sessions;

namespace Keel.Services.Background;

/// <summary>
/// <see cref="IBackgroundSession"/> of Android: a foreground service that keeps the process alive while the
/// application is elsewhere and shows what is running in a permanent notification.
/// </summary>
/// <remarks>
/// <para>
/// The service itself — <see cref="KeelBackgroundService"/> — is declared by the application in its manifest,
/// because the foreground service type belongs to the work: a call, a sync and a playback need different
/// types and different permissions. See the "Background session" section of the README.
/// </para>
/// <para>
/// The notification permission is asked through <see cref="INotificationService"/> before the first start.
/// A refusal does not stop the service — Android keeps it running with a notification the user may not see —
/// so the application that really needs the message checks <c>RequestPermissionAsync</c> itself.
/// </para>
/// <para>
/// The system, not the application, may end the service: the manifest may be missing, starting from the
/// background may be restricted, the time limit of the type may be reached. Such a stop reaches the
/// application through <see cref="IBackgroundSession.Stopped"/> with its reason, on the UI thread when the
/// head registered a dispatcher; a refusal to start reports <c>false</c> from
/// <see cref="IBackgroundSession.StartAsync"/> and never throws.
/// </para>
/// </remarks>
public sealed class AndroidBackgroundSession : BackgroundSessionBase, IKeelDefault
{
    private readonly Context _context;
    private readonly INotificationService _notifications;

    /// <summary>
    /// Creates the session over the context that starts the service and the notification port that asks for
    /// the permission; <c>AddKeelAndroid</c> passes the activity and the port it registered.
    /// </summary>
    /// <param name="context">Context that starts the foreground service, usually the activity.</param>
    /// <param name="notifications">Notification port of the head.</param>
    public AndroidBackgroundSession(Context context, INotificationService notifications)
      : this(context, notifications, null)
    {
    }

    /// <summary>
    /// Creates the session over the context, the notification port and the dispatcher that raises the stop on
    /// the UI thread when the system reports it from another thread.
    /// </summary>
    /// <param name="context">Context that starts the foreground service, usually the activity.</param>
    /// <param name="notifications">Notification port of the head.</param>
    /// <param name="dispatcher">Dispatcher of the head; <c>null</c> keeps the thread of the system.</param>
    public AndroidBackgroundSession(
      Context context,
      INotificationService notifications,
      IUiDispatcher? dispatcher)
      : base(dispatcher)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(notifications);

        _context = context;
        _notifications = notifications;
        AndroidBackgroundSessionBridge.AttachSession(this);
    }

    /// <inheritdoc />
    public override bool IsSupported => OperatingSystem.IsAndroidVersionAtLeast(26);

    /// <inheritdoc />
    protected override Task<bool> StartCoreAsync(
      BackgroundSessionRequest request,
      CancellationToken cancellationToken) => SendAsync(request, cancellationToken);

    /// <inheritdoc />
    protected override Task UpdateCoreAsync(
      BackgroundSessionRequest request,
      CancellationToken cancellationToken) => SendAsync(request, cancellationToken);

    /// <inheritdoc />
    protected override Task StopCoreAsync(CancellationToken cancellationToken)
    {
        // The service belongs to the system once it is started: it is asked to stop through the link of the
        // process, not through a new intent that background start restrictions would reject.
        if (!AndroidBackgroundSessionBridge.StopService())
        {
            // The start was accepted but the system has not created the service yet, so there is no object to
            // ask; stopping it by intent keeps the notification from appearing after the session has ended.
            _context.StopService(new Intent(_context, typeof(KeelBackgroundService)));
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// Reports the end of the service to the session.
    /// </summary>
    internal void HandleSystemStop(BackgroundSessionStopReason reason, string? message) =>
      ReportStopped(reason, message);

    private async Task<bool> SendAsync(
      BackgroundSessionRequest request,
      CancellationToken cancellationToken)
    {
        await _notifications.RequestPermissionAsync(cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();

        var intent = new Intent(_context, typeof(KeelBackgroundService));
        intent.SetAction(KeelBackgroundService.StartAction);
        intent.PutExtra(KeelBackgroundService.ReasonExtra, request.Reason);
        intent.PutExtra(KeelBackgroundService.TitleExtra, request.Title);

        if (request.Body is not null)
        {
            intent.PutExtra(KeelBackgroundService.BodyExtra, request.Body);
        }

        try
        {
            _context.StartForegroundService(intent);

            return true;
        }
        catch (Java.Lang.SecurityException exception)
        {
            // The manifest lacks the service, its type or the permission of that type.
            ReportStopped(BackgroundSessionStopReason.PermissionDenied, exception.Message);

            return false;
        }
        catch (Exception exception)
        {
            // Android 12 and later refuse a background start without an exemption; Android 14 refuses a type
            // it cannot vouch for. Both are "not now", not a broken application.
            ReportStopped(BackgroundSessionStopReason.SystemRestricted, exception.Message);

            return false;
        }
    }
}
