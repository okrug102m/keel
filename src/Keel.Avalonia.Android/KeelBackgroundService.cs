using Android.Content;
using Android.OS;
using Keel.Abstractions;

using Keel.Models;

namespace Keel.Services;

/// <summary>
/// The foreground service behind <see cref="AndroidBackgroundSession"/>: it shows the permanent notification
/// and keeps the process alive until the application stops the session or the system ends it.
/// </summary>
/// <remarks>
/// <para>
/// The application declares this type in <c>AndroidManifest.xml</c>, because the foreground service type —
/// <c>dataSync</c>, <c>mediaPlayback</c>, <c>phoneCall</c> — and the permission of that type belong to the work,
/// not to the framework. A missing declaration makes Android refuse the start, which the session reports as
/// <see cref="BackgroundSessionStopReason.PermissionDenied"/> or
/// <see cref="BackgroundSessionStopReason.SystemRestricted"/> instead of throwing.
/// </para>
/// <para>
/// The service is not sticky: a restart without the request of the application would have nothing to continue.
/// A stop the application asked for raises no event; every other destruction is reported to the session as
/// <see cref="BackgroundSessionStopReason.Interrupted"/>.
/// </para>
/// </remarks>
public sealed class KeelBackgroundService : Service
{
    internal const string StartAction = "keel.background.start";
    internal const string StopAction = "keel.background.stop";
    internal const string ReasonExtra = "keel.background.reason";
    internal const string TitleExtra = "keel.background.title";
    internal const string BodyExtra = "keel.background.body";

    private const string ChannelId = "keel.background";
    private const string ChannelName = "Keel background";
    private const int NotificationId = 0x4B4C42;

    private volatile bool _requestedStop;

    /// <inheritdoc />
    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        AndroidBackgroundSessionBridge.AttachService(this);

        if (intent?.Action == StopAction)
        {
            StopFromSession();

            return StartCommandResult.NotSticky;
        }

        if (intent is null)
        {
            // A restart without a request: the work it belonged to is known only to the application, which is
            // not running, so there is nothing to continue.
            AndroidBackgroundSessionBridge.ReportStopped(
              BackgroundSessionStopReason.Interrupted,
              "The foreground service was restarted without its request.");
            StopFromSession();

            return StartCommandResult.NotSticky;
        }

        try
        {
            EnsureChannel();
            StartForeground(NotificationId, BuildNotification(intent));
        }
        catch (Java.Lang.SecurityException exception)
        {
            // A declaration or a permission is missing; the session turns to not running with the reason.
            AndroidBackgroundSessionBridge.ReportStopped(
              BackgroundSessionStopReason.PermissionDenied,
              exception.Message);
            StopFromSession();
        }
        catch (Exception exception)
        {
            // A type the system does not accept, or a start the system forbids: nothing to keep alive.
            AndroidBackgroundSessionBridge.ReportStopped(
              BackgroundSessionStopReason.SystemRestricted,
              exception.Message);
            StopFromSession();
        }

        return StartCommandResult.NotSticky;
    }

    /// <inheritdoc />
    public override IBinder? OnBind(Intent? intent) => null;

    /// <inheritdoc />
    public override void OnDestroy()
    {
        AndroidBackgroundSessionBridge.DetachService(this);

        if (!_requestedStop)
        {
            AndroidBackgroundSessionBridge.ReportStopped(
              BackgroundSessionStopReason.Interrupted,
              "The system destroyed the foreground service.");
        }

        base.OnDestroy();
    }

    /// <summary>
    /// Ends the session at the request of <see cref="AndroidBackgroundSession"/>: the notification goes away
    /// and the destruction that follows is not reported as a stop of the system.
    /// </summary>
    internal void StopFromSession()
    {
        _requestedStop = true;
        StopForeground(StopForegroundFlags.Remove);
        StopSelf();
    }

    private void EnsureChannel()
    {
        if (GetSystemService(Context.NotificationService) is not NotificationManager manager
          || manager.GetNotificationChannel(ChannelId) is not null)
        {
            return;
        }

        // Low importance: a permanent notification announces the work, it does not interrupt for it. The
        // application that needs to be heard raises its own notification through INotificationService.
        manager.CreateNotificationChannel(
          new NotificationChannel(ChannelId, ChannelName, NotificationImportance.Low));
    }

    private Notification BuildNotification(Intent intent)
    {
        var builder = new Notification.Builder(this, ChannelId)
          .SetContentTitle(intent.GetStringExtra(TitleExtra) ?? ChannelName)
          .SetSmallIcon(SmallIcon())
          .SetOngoing(true)
          .SetOnlyAlertOnce(true)
          .SetShowWhen(false)
          .SetCategory(Notification.CategoryService);

        if (intent.GetStringExtra(BodyExtra) is { } body)
        {
            builder.SetContentText(body);
        }

        if (ContentIntent() is { } contentIntent)
        {
            builder.SetContentIntent(contentIntent);
        }

        return builder.Build();
    }

    private PendingIntent? ContentIntent()
    {
        if (PackageName is not { } package)
        {
            return null;
        }

        var launch = PackageManager?.GetLaunchIntentForPackage(package);

        if (launch is null)
        {
            return null;
        }

        launch.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop | ActivityFlags.NewTask);

        return PendingIntent.GetActivity(
          this,
          0,
          launch,
          PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);
    }

    private int SmallIcon()
    {
        var icon = ApplicationInfo?.Icon ?? 0;

        return icon != 0 ? icon : global::Android.Resource.Drawable.IcDialogInfo;
    }
}
