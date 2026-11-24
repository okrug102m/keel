namespace Keel.Notifications.Services;

/// <summary>
/// The portable half of the package: turns a <see cref="RichNotification"/> into a checked
/// <see cref="RichNotificationPlan"/>, applies the channel policy and maps identifiers on both sides of the
/// presenter.
/// </summary>
internal sealed class RichNotificationService : IRichNotificationService
{
    private readonly IRichNotificationPresenter _presenter;
    private EventHandler<RichNotificationActionEvent>? _actionInvoked;
    private RichNotificationActionEvent? _pendingAction;

    internal RichNotificationService(IRichNotificationPresenter presenter)
    {
        ArgumentNullException.ThrowIfNull(presenter);

        _presenter = presenter;
    }

    public event EventHandler<RichNotificationActionEvent>? ActionInvoked
    {
        add
        {
            ArgumentNullException.ThrowIfNull(value);

            _actionInvoked += value;

            // A button tapped while the application was not running arrives before anyone listens. The tap is
            // kept, so the first subscriber still gets it; the core keeps the same tap as an activation.
            if (_pendingAction is { } pending)
            {
                _pendingAction = null;
                value(this, pending);
            }
        }

        remove => _actionInvoked -= value;
    }

    public event EventHandler<RichNotificationReplyEvent>? ReplyReceived;

    public Task ShowAsync(RichNotification notification, CancellationToken cancellationToken = default)
    {
        var plan = RichNotificationPlan.Create(notification);

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.CompletedTask;
        }

        var channel = NotificationChannelPlan.Decide(
          _presenter.ImportanceOf(plan.Channel.Id),
          plan.Channel.Importance);

        if (channel.Create)
        {
            _presenter.CreateChannel(plan.Channel, channel.Importance);
        }

        _presenter.Show(NotificationIds.Stable(plan.Id), plan);

        return Task.CompletedTask;
    }

    public Task CancelAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        if (!cancellationToken.IsCancellationRequested)
        {
            _presenter.Cancel(NotificationIds.Stable(id));
        }

        return Task.CompletedTask;
    }

    public Task CancelAllAsync(CancellationToken cancellationToken = default)
    {
        if (!cancellationToken.IsCancellationRequested)
        {
            _presenter.CancelAll();
        }

        return Task.CompletedTask;
    }

    internal void RaiseAction(RichNotificationActionEvent args)
    {
        if (_actionInvoked is null)
        {
            _pendingAction = args;

            return;
        }

        _actionInvoked(this, args);
    }

    internal void RaiseReply(RichNotificationReplyEvent args) => ReplyReceived?.Invoke(this, args);
}
