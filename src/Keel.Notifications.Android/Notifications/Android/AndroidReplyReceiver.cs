using Android.Content;


namespace Keel.Notifications.Android;

/// <summary>
/// Receiver of the inline reply: the <c>RemoteInput</c> of Android hands the text to a broadcast, and this
/// receiver turns it into <see cref="RichNotificationReplyEvent"/>.
/// </summary>
/// <remarks>
/// The receiver is registered at run time with <c>NotExported</c>, so no other application can post a reply to
/// it. The price of a run-time receiver is that it exists only while the process does: a notification that
/// outlives the process should offer an action with a payload instead of a reply.
/// </remarks>
internal sealed class AndroidReplyReceiver : BroadcastReceiver
{
    internal const string Action = "keel.notifications.rich.reply";

    private readonly Action<Intent> _reply;

    internal AndroidReplyReceiver(Action<Intent> reply)
    {
        ArgumentNullException.ThrowIfNull(reply);

        _reply = reply;
    }

    public override void OnReceive(Context? context, Intent? intent)
    {
        if (intent is not null)
        {
            _reply(intent);
        }
    }
}
