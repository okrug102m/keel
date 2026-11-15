using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Notification screen: the port shows a system message and hands the tap back. The desktop registers a no-op,
/// so the same code runs everywhere and <c>IsSupported</c> tells the screen whether the platform can show it.
/// </summary>
[View(typeof(NotificationsView))]
[Route("notifications")]
public partial class NotificationsViewModel : ViewModel
{
    private readonly INotificationService _notifications;

    /// <summary>Creates the screen over the notification port.</summary>
    /// <param name="notifications">Port of the platform; a no-op where there are no notifications.</param>
    public NotificationsViewModel(INotificationService notifications)
    {
        ArgumentNullException.ThrowIfNull(notifications);

        _notifications = notifications;
        _notifications.Activated += OnActivated;

        Status = notifications.IsSupported
          ? "Платформа умеет показывать уведомления."
          : "Это десктоп: зарегистрирован NoopNotificationService, IsSupported = false, вызовы ничего не делают.";
    }

    /// <summary>Line under the buttons.</summary>
    [Observable]
    public partial string? Status { get; set; }

    /// <summary>Payload of the last tap, when the platform delivered one.</summary>
    [Observable]
    public partial string? Activation { get; set; }

    /// <summary>Asks for the permission once; a refusal is not an error.</summary>
    [Command]
    private async Task AskAsync(CancellationToken cancellationToken)
    {
        var allowed = await _notifications.RequestPermissionAsync(cancellationToken).ConfigureAwait(true);

        Status = allowed
          ? "Разрешение получено — можно показывать."
          : "Разрешения нет: платформа не спросит второй раз, и приложение просто не показывает уведомление.";
    }

    /// <summary>Shows the notification; a repeat with the same id replaces the previous one.</summary>
    [Command]
    private async Task ShowAsync(CancellationToken cancellationToken)
    {
        await _notifications
          .ShowAsync(
            new NotificationMessage("keel.demo", "Keel", "Откройте приложение — оно вернётся к этому экрану.", Payload: "notifications"),
            cancellationToken)
          .ConfigureAwait(true);

        Status = "Уведомление отправлено в порт.";
    }

    /// <summary>Removes every notification this application has shown.</summary>
    [Command]
    private async Task ClearAsync(CancellationToken cancellationToken)
    {
        await _notifications.CancelAllAsync(cancellationToken).ConfigureAwait(true);

        Status = "Все уведомления сняты.";
    }

    /// <inheritdoc />
    public override void OnDestroy()
    {
        _notifications.Activated -= OnActivated;

        base.OnDestroy();
    }

    private void OnActivated(object? sender, NotificationActivation activation)
    {
        _ = sender;

        Activation = $"{activation.Id}: {activation.Payload ?? "без нагрузки"}";
    }
}
