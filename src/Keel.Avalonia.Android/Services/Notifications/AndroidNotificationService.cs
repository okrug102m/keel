using Android.Content;
using Keel.Abstractions.Services;

using Keel.Models.Notifications;


namespace Keel.Services.Notifications;

/// <summary>
/// <see cref="INotificationService"/> for Android: a notification channel, the runtime permission of Android 13
/// and the activity that opens when the user taps the notification.
/// </summary>
/// <remarks>
/// <para>
/// The service keeps the intent that carried the tap: <see cref="HandleIntent"/> is what the activity calls from
/// <c>OnCreate</c> and <c>OnNewIntent</c>, and the payload of the notification is handed back through
/// <see cref="TakeActivation"/> or <see cref="Activated"/>. Without those two calls nothing is pulled into the
/// application, which is the only part of the work that lives outside this type.
/// </para>
/// <para>
/// The permission is asked once: Android does not show the dialog again after a refusal, so a second call
/// reports the stored answer instead of pretending to ask. A refusal never throws — notifications are simply not
/// shown, and <see cref="RequestPermissionAsync"/> reports <c>false</c>.
/// </para>
/// </remarks>
public sealed class AndroidNotificationService : INotificationService, IKeelDefault
{
    private const string ChannelId = "keel.default";
    private const string SilentChannelId = "keel.silent";
    private const string ChannelName = "Keel";
    private const int PermissionRequestCode = 0x4B4C;
    private const string PayloadExtra = "keel.notification.payload";
    private const string IdExtra = "keel.notification.id";
    private const int MinimumPermissionVersion = 33;

    private readonly Activity _activity;
    private readonly NotificationManager? _manager;
    private TaskCompletionSource<bool>? _permission;
    private bool _asked;
    private NotificationActivation? _pending;

    /// <summary>
    /// Creates the service over the activity notifications open and the manager that shows them.
    /// </summary>
    /// <param name="activity">Running activity of the application.</param>
    public AndroidNotificationService(Activity activity)
    {
        ArgumentNullException.ThrowIfNull(activity);

        _activity = activity;
        _manager = activity.GetSystemService(Context.NotificationService) as NotificationManager;
    }

    /// <inheritdoc />
    public bool IsSupported => _manager is not null;

    /// <inheritdoc />
    public event EventHandler<NotificationActivation>? Activated;

    /// <inheritdoc />
    public Task<bool> RequestPermissionAsync(CancellationToken cancellationToken = default)
    {
        if (_manager is null)
        {
            return Task.FromResult(false);
        }

        if (OperatingSystem.IsAndroidVersionAtLeast(MinimumPermissionVersion))
        {
            return AskPermissionAsync();
        }

        return Task.FromResult(true);
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage(
      "Interoperability",
      "CA1416:Validate platform compatibility",
      Justification = "Notification permission exists since Android 13; RequestPermissionAsync checks the version before calling this method, and the analyzer does not follow the guard through the call.")]
    private Task<bool> AskPermissionAsync()
    {
        if (HasPermission())
        {
            return Task.FromResult(true);
        }

        if (_asked)
        {
            return Task.FromResult(false);
        }

        _asked = true;
        _permission = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _activity.RequestPermissions([global::Android.Manifest.Permission.PostNotifications], PermissionRequestCode);

        return _permission.Task;
    }

    /// <summary>
    /// Reports the answer of the system permission dialog; the activity calls it from
    /// <c>OnRequestPermissionsResult</c>.
    /// </summary>
    /// <param name="granted">Whether the user allowed notifications.</param>
    public void OnPermissionResult(bool granted)
    {
        _permission?.TrySetResult(granted);
        _permission = null;
    }

    /// <inheritdoc />
    public Task ShowAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (_manager is null || cancellationToken.IsCancellationRequested)
        {
            return Task.CompletedTask;
        }

        EnsureChannel(message.Silent);

        var intent = IntentFor(message);
        var notification = new Notification.Builder(_activity, message.Silent ? SilentChannelId : ChannelId)
          .SetContentTitle(message.Title)
          .SetContentText(message.Body)
          .SetSmallIcon(SmallIcon())
          .SetAutoCancel(true)
          .SetContentIntent(intent)
          .Build();

        _manager.Notify(StableId(message.Id), notification);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task CancelAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(id);

        _manager?.Cancel(StableId(id));

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task CancelAllAsync(CancellationToken cancellationToken = default)
    {
        _manager?.CancelAll();

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public NotificationActivation? TakeActivation()
    {
        var pending = _pending;
        _pending = null;

        return pending;
    }

    /// <summary>
    /// Reads the notification a launch or a resume came from; the activity calls it from <c>OnCreate</c> and
    /// <c>OnNewIntent</c>.
    /// </summary>
    /// <param name="intent">Intent the activity received.</param>
    /// <returns><c>true</c> when the intent carried a tap on a notification.</returns>
    public bool HandleIntent(Intent? intent)
    {
        if (intent?.GetStringExtra(IdExtra) is not { } id)
        {
            return false;
        }

        var activation = new NotificationActivation(id, intent.GetStringExtra(PayloadExtra));
        _pending = activation;
        Activated?.Invoke(this, activation);

        return true;
    }

    private static int StableId(string id)
    {
        // The .NET string hash is randomised per process, so the notification id is computed here:
        // otherwise a Cancel after a restart would not find what the previous run showed.
        var hash = 2166136261u;

        foreach (var symbol in id)
        {
            hash = (hash ^ symbol) * 16777619u;
        }

        return (int)(hash & 0x7FFFFFFF);
    }

    private PendingIntent? IntentFor(NotificationMessage message)
    {
        if (_activity.PackageName is not { } package)
        {
            return null;
        }

        var launch = _activity.PackageManager?.GetLaunchIntentForPackage(package);

        if (launch is null)
        {
            return null;
        }

        launch.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop | ActivityFlags.NewTask);
        launch.PutExtra(IdExtra, message.Id);

        if (message.Payload is not null)
        {
            launch.PutExtra(PayloadExtra, message.Payload);
        }

        return PendingIntent.GetActivity(
          _activity,
          StableId(message.Id),
          launch,
          PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);
    }

    private int SmallIcon()
    {
        var icon = _activity.ApplicationInfo?.Icon ?? 0;

        return icon != 0 ? icon : global::Android.Resource.Drawable.IcDialogInfo;
    }

    [System.Diagnostics.CodeAnalysis.SuppressMessage(
      "Interoperability",
      "CA1416:Validate platform compatibility",
      Justification = "Notification permission exists since Android 13; the only caller is guarded by the version check.")]
    private bool HasPermission()
    {
        return _activity.CheckSelfPermission(global::Android.Manifest.Permission.PostNotifications)
          == global::Android.Content.PM.Permission.Granted;
    }

    private void EnsureChannel(bool silent)
    {
        var id = silent ? SilentChannelId : ChannelId;

        if (_manager is null || _manager.GetNotificationChannel(id) is not null)
        {
            return;
        }

        // Silence is a separate channel of low importance: on Android 8 and above the sound is set by the channel,
        // not by a flag of the notification itself.
        var importance = silent ? NotificationImportance.Low : NotificationImportance.Default;
        var name = silent ? ChannelName + " (silent)" : ChannelName;

        _manager.CreateNotificationChannel(new NotificationChannel(id, name, importance));
    }
}
