using Keel.Abstractions.Services;
using UserNotifications;

using Keel.Models.Notifications;


namespace Keel.Services.Notifications;

/// <summary>
/// <see cref="INotificationService"/> for iOS: a local notification through <c>UNUserNotificationCenter</c> and
/// the tap that comes back through its delegate.
/// </summary>
/// <remarks>
/// <para>
/// The delegate is installed in the constructor, so the service has to be created while the application is
/// starting — a tap that launched the application arrives right after that. Until somebody subscribes to
/// <see cref="Activated"/>, the activation is kept and returned by <see cref="TakeActivation"/>.
/// </para>
/// <para>
/// The authorization is requested once: the system remembers a refusal and shows no dialog again, so a second
/// call reports the stored answer. A refusal never throws — the notification is simply not delivered.
/// </para>
/// </remarks>
public sealed class IosNotificationService : INotificationService, IDisposable, IKeelDefault
{
    private const string PayloadKey = "keel.notification.payload";
    private const string IdKey = "keel.notification.id";

    private readonly ActivationDelegate _delegate;
    private NotificationActivation? _pending;

    /// <summary>
    /// Creates the service and installs the delegate that receives taps; call it while the application starts.
    /// </summary>
    public IosNotificationService()
    {
        _delegate = new ActivationDelegate(OnActivated);
        UNUserNotificationCenter.Current.Delegate = _delegate;
    }

    /// <inheritdoc />
    public bool IsSupported => true;

    /// <inheritdoc />
    public event EventHandler<NotificationActivation>? Activated;

    /// <inheritdoc />
    public async Task<bool> RequestPermissionAsync(CancellationToken cancellationToken = default)
    {
        var result = await UNUserNotificationCenter.Current
          .RequestAuthorizationAsync(UNAuthorizationOptions.Alert | UNAuthorizationOptions.Badge | UNAuthorizationOptions.Sound)
          .ConfigureAwait(true);

        return result.Item1;
    }

    /// <inheritdoc />
    public async Task ShowAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        var content = new UNMutableNotificationContent
        {
            Title = message.Title,
            Body = message.Body ?? string.Empty,
            Sound = message.Silent ? null : UNNotificationSound.Default,
            UserInfo = NSDictionary.FromObjectsAndKeys(
              [new NSString(message.Payload ?? string.Empty), new NSString(message.Id)],
              [new NSString(PayloadKey), new NSString(IdKey)]),
        };

        // The request identifier matches the notification identifier: a repeat replaces the previous one, and
        // RemovePendingNotificationRequests finds it by the same key.
        var request = UNNotificationRequest.FromIdentifier(message.Id, content, trigger: null);

        await UNUserNotificationCenter.Current.AddNotificationRequestAsync(request).ConfigureAwait(true);
    }

    /// <inheritdoc />
    public Task CancelAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(id);

        var ids = new[] { id };

        UNUserNotificationCenter.Current.RemoveDeliveredNotifications(ids);
        UNUserNotificationCenter.Current.RemovePendingNotificationRequests(ids);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task CancelAllAsync(CancellationToken cancellationToken = default)
    {
        UNUserNotificationCenter.Current.RemoveAllDeliveredNotifications();
        UNUserNotificationCenter.Current.RemoveAllPendingNotificationRequests();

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
    /// Detaches the delegate from the notification center, so a disposed container holds nothing of it.
    /// </summary>
    public void Dispose()
    {
        if (ReferenceEquals(UNUserNotificationCenter.Current.Delegate, _delegate))
        {
            UNUserNotificationCenter.Current.Delegate = null!;
        }

        _delegate.Dispose();
    }

    private void OnActivated(NotificationActivation activation)
    {
        _pending = activation;
        Activated?.Invoke(this, activation);
    }

    /// <summary>
    /// Receives the tap and keeps the payload until the application asks for it.
    /// </summary>
    private sealed class ActivationDelegate : UNUserNotificationCenterDelegate
    {
        private readonly Action<NotificationActivation> _onActivated;

        public ActivationDelegate(Action<NotificationActivation> onActivated) => _onActivated = onActivated;

        public override void DidReceiveNotificationResponse(
          UNUserNotificationCenter center,
          UNNotificationResponse response,
          Action completionHandler)
        {
            var content = response.Notification.Request.Content;
            var payload = content.UserInfo?[new NSString(PayloadKey)] as NSString;

            _onActivated(new NotificationActivation(response.Notification.Request.Identifier, payload?.ToString()));

            completionHandler();
        }
    }
}
