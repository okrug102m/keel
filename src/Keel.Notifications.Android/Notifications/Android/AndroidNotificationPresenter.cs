using Android.Content;
using Android.Graphics;
using AndroidX.Core.App;
using AndroidX.Core.Content;
using AndroidX.Core.Graphics.Drawable;
using Person = AndroidX.Core.App.Person;
using RemoteInput = AndroidX.Core.App.RemoteInput;

using Keel.Notifications.Models;
using Keel.Notifications.Services;

namespace Keel.Notifications.Android;

/// <summary>
/// <see cref="IRichNotificationPresenter"/> over <c>NotificationCompat</c>: the channels, the conversation
/// layout, the buttons, the inline reply, the progress bar and the tap that returns to the application.
/// </summary>
/// <remarks>
/// <para>
/// The presenter owns the object of the activity and the <c>RemoteInput</c> receiver, so it is created together
/// with the service and disposed with it. Everything it needs from the system goes through
/// <c>NotificationManagerCompat</c>, which keeps the behaviour of the notification the same from Android 8 to
/// the current release.
/// </para>
/// <para>
/// The tap of the notification and of a button is an intent of the launch activity carrying the extras of the
/// core; the reply is a broadcast of <see cref="AndroidReplyReceiver"/>. That is the whole routing: no service
/// of its own, nothing to declare in the manifest beyond the permissions.
/// </para>
/// <para>
/// The calls of the AndroidX builders are statements rather than chains because the bindings mark every
/// returned builder as nullable; a chain would need a null-forgiving operator at each step and hide a real one.
/// </para>
/// </remarks>
internal sealed class AndroidNotificationPresenter : IRichNotificationPresenter, IDisposable
{
    private readonly Activity _activity;
    private readonly NotificationManagerCompat _manager;
    private readonly int _smallIcon;
    private AndroidReplyReceiver? _receiver;
    private bool _disposed;

    internal AndroidNotificationPresenter(Activity activity)
    {
        ArgumentNullException.ThrowIfNull(activity);

        _activity = activity;
        // From() creates the wrapper around the service of the activity; the binding marks it nullable, but
        // the only null it could be is a context without a notification service, which an activity is not.
        _manager = NotificationManagerCompat.From(activity)
          ?? throw new InvalidOperationException("The activity has no notification manager.");
        _smallIcon = activity.ApplicationInfo?.Icon is { } icon && icon != 0
          ? icon
          : global::Android.Resource.Drawable.IcDialogInfo;
    }

    /// <summary>
    /// Raised when the text of an inline reply arrives.
    /// </summary>
    internal event EventHandler<RichNotificationReplyEvent>? ReplyReceived;

    public RichNotificationImportance? ImportanceOf(string channelId)
    {
        var channel = _manager.GetNotificationChannel(channelId);

        return channel is null ? null : (RichNotificationImportance)channel.Importance;
    }

    public void CreateChannel(RichNotificationChannel channel, RichNotificationImportance importance)
    {
        ArgumentNullException.ThrowIfNull(channel);

        var builder = new NotificationChannelCompat.Builder(channel.Id, (int)importance);
        builder.SetName(channel.Name);
        builder.SetDescription(channel.Description);

        _manager.CreateNotificationChannel(builder.Build());
    }

    public void Show(int id, RichNotificationPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);

        var builder = new NotificationCompat.Builder(_activity, plan.Channel.Id);
        builder.SetContentTitle(plan.Title);
        builder.SetSmallIcon(_smallIcon);
        builder.SetAutoCancel(true);
        builder.SetOnlyAlertOnce(plan.OnlyAlertOnce);
        builder.SetShowWhen(true);

        var content = ContentIntent(plan);

        if (content is not null)
        {
            builder.SetContentIntent(content);
        }

        if (plan.Text is { } text)
        {
            builder.SetContentText(text);
        }

        if (plan.SubText is { } subText)
        {
            builder.SetSubText(subText);
        }

        if (plan.GroupKey is { } group)
        {
            builder.SetGroup(group);
        }

        if (Decode(plan.Avatar) is { } avatar)
        {
            builder.SetLargeIcon(avatar);
        }

        if (plan.Progress is { } progress)
        {
            builder.SetProgress(progress.Max, progress.Current, progress.Indeterminate);
        }

        if (plan.TimeoutAfter is { } timeout)
        {
            builder.SetTimeoutAfter((long)timeout.TotalMilliseconds);
        }

        if (plan.FullScreenIntent && content is not null)
        {
            builder.SetFullScreenIntent(content, true);
        }

        if (plan.UsesMessagingStyle)
        {
            builder.SetStyle(Messaging(plan));
        }
        else if (plan.Text is { } body)
        {
            builder.SetStyle(new NotificationCompat.BigTextStyle().BigText(body));
        }

        foreach (var action in plan.Actions)
        {
            if (Button(plan, action) is { } button)
            {
                builder.AddAction(button);
            }
        }

        if (plan.Reply is { } reply && ReplyButton(plan, reply) is { } replyButton)
        {
            EnsureReceiver();
            builder.AddAction(replyButton);
        }

        _manager.Notify(id, builder.Build());
    }

    public void Cancel(int id) => _manager.Cancel(id);

    public void CancelAll() => _manager.CancelAll();

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        if (_receiver is not null)
        {
            _activity.UnregisterReceiver(_receiver);
            _receiver = null;
        }
    }

    private static Bitmap? Decode(byte[]? image) =>
      image is { Length: > 0 } bytes ? BitmapFactory.DecodeByteArray(bytes, 0, bytes.Length) : null;

    private NotificationCompat.MessagingStyle Messaging(RichNotificationPlan plan)
    {
        var person = plan.Person!;

        var sender = new Person.Builder();
        sender.SetName(person.Name);

        if (Decode(person.Avatar) is { } avatar)
        {
            sender.SetIcon(IconCompat.CreateWithBitmap(avatar));
        }

        // The style needs the owner of the conversation to tell an incoming message from an outgoing one; the
        // label of the application is the one name the package knows without asking the application for it.
        var owner = _activity.PackageManager is { } packages
          ? _activity.ApplicationInfo?.LoadLabel(packages)?.ToString()
          : null;

        var self = new Person.Builder();
        self.SetName(string.IsNullOrWhiteSpace(owner) ? _activity.PackageName : owner);
        self.SetKey("keel.owner");

        var style = new NotificationCompat.MessagingStyle(self.Build())!;
        style.SetConversationTitle(plan.Title);
        style.AddMessage(plan.Text ?? string.Empty, Java.Lang.JavaSystem.CurrentTimeMillis(), sender.Build());

        return style;
    }

    private NotificationCompat.Action? Button(RichNotificationPlan plan, RichNotificationAction action)
    {
        var intent = ActionIntent(plan, action);

        if (intent is null)
        {
            return null;
        }

        var icon = Decode(action.Icon) is { } image
          ? IconCompat.CreateWithBitmap(image)
          : IconCompat.CreateWithResource(_activity, _smallIcon);

        var builder = new NotificationCompat.Action.Builder(icon, action.Title, intent);

        return builder.Build();
    }

    private NotificationCompat.Action? ReplyButton(RichNotificationPlan plan, RichNotificationReply reply)
    {
        var intent = ReplyIntent(plan, reply);

        if (intent is null)
        {
            return null;
        }

        var input = new RemoteInput.Builder(reply.Key);
        input.SetLabel(reply.Hint);

        var icon = IconCompat.CreateWithResource(_activity, _smallIcon);
        var builder = new NotificationCompat.Action.Builder(icon, reply.Hint, intent);
        builder.AddRemoteInput(input.Build());
        builder.SetAllowGeneratedReplies(true);

        return builder.Build();
    }

    private PendingIntent? Launch(Intent intent, int requestCode) =>
      PendingIntent.GetActivity(
        _activity,
        requestCode,
        intent,
        PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

    private PendingIntent? ContentIntent(RichNotificationPlan plan)
    {
        var launch = LaunchIntent();

        if (launch is null)
        {
            return null;
        }

        launch.PutExtra(NotificationRoute.Id, plan.Id);
        launch.PutExtra(NotificationRoute.Notification, plan.Id);

        if (plan.Payload is not null)
        {
            launch.PutExtra(NotificationRoute.Payload, plan.Payload);
        }

        return Launch(launch, NotificationIds.Stable(plan.Id));
    }

    private PendingIntent? ActionIntent(RichNotificationPlan plan, RichNotificationAction action)
    {
        var launch = LaunchIntent();

        if (launch is null)
        {
            return null;
        }

        // A button is also a way back into the application: the extras of the core make it a tap, so a cold
        // start lands on the same activation as a tap on the body and the navigation stays one.
        launch.PutExtra(NotificationRoute.Id, plan.Id);
        launch.PutExtra(NotificationRoute.Notification, plan.Id);
        launch.PutExtra(NotificationRoute.Action, action.Id);

        if (plan.Payload is not null)
        {
            launch.PutExtra(NotificationRoute.Payload, plan.Payload);
        }

        if (action.Payload is not null)
        {
            launch.PutExtra(NotificationRoute.ActionPayload, action.Payload);
        }

        return Launch(launch, NotificationIds.Stable(plan.Id + "/" + action.Id));
    }

    private PendingIntent? ReplyIntent(RichNotificationPlan plan, RichNotificationReply reply)
    {
        if (_activity.PackageName is not { } package)
        {
            return null;
        }

        var intent = new Intent(AndroidReplyReceiver.Action);
        intent.SetPackage(package);
        intent.PutExtra(NotificationRoute.Notification, plan.Id);
        intent.PutExtra(NotificationRoute.ReplyKey, reply.Key);

        if (plan.Payload is not null)
        {
            intent.PutExtra(NotificationRoute.Payload, plan.Payload);
        }

        return PendingIntent.GetBroadcast(
          _activity,
          NotificationIds.Stable(plan.Id + "/" + reply.Key),
          intent,
          PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);
    }

    private Intent? LaunchIntent()
    {
        if (_activity.PackageName is not { } package)
        {
            return null;
        }

        var launch = _activity.PackageManager?.GetLaunchIntentForPackage(package);

        launch?.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop | ActivityFlags.NewTask);

        return launch;
    }

    private void EnsureReceiver()
    {
        if (_receiver is not null)
        {
            return;
        }

        _receiver = new AndroidReplyReceiver(HandleReply);
        ContextCompat.RegisterReceiver(
          _activity,
          _receiver,
          new IntentFilter(AndroidReplyReceiver.Action),
          ContextCompat.ReceiverNotExported);
    }

    private void HandleReply(Intent intent)
    {
        if (intent.GetStringExtra(NotificationRoute.ReplyKey) is not { } key)
        {
            return;
        }

        var text = RemoteInput.GetResultsFromIntent(intent)?.GetCharSequence(key)?.ToString();

        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        ReplyReceived?.Invoke(this, new RichNotificationReplyEvent(
          intent.GetStringExtra(NotificationRoute.Notification) ?? string.Empty,
          key,
          text,
          intent.GetStringExtra(NotificationRoute.Payload)));
    }
}
