using System.Collections.Concurrent;
using Keel.Abstractions;
using Keel.Models;
using Keel.Web;

namespace Keel.Services;

/// <summary>
/// <see cref="INotificationService"/> of the browser: the notification of the page and the tap that brings the tab
/// back into focus.
/// </summary>
/// <remarks>
/// <para>
/// The page asks for the permission once and remembers the answer; a refusal is not an error and the call
/// reports <c>false</c>. A notification lives while the application is open, because the page shows it and the
/// page is what closes it: a tap that would start the application from scratch does not exist here, so
/// <see cref="TakeActivation"/> answers <c>null</c> and the tap of a running application arrives through
/// <see cref="Activated"/>.
/// </para>
/// <para>
/// The service subscribes to the taps on the first call; the delegate is held for the lifetime of the instance,
/// because the page keeps a reference to the .NET function.
/// </para>
/// </remarks>
public sealed class WebNotificationService : INotificationService, IKeelDefault
{
    private readonly IUiDispatcher _dispatcher;
    private readonly Action<string, string?> _tap;
    private readonly ConcurrentQueue<NotificationActivation> _pending = new();

    /// <summary>Creates the service and starts listening to the taps of the page.</summary>
    /// <param name="dispatcher">Dispatcher that raises the activation on the UI thread.</param>
    public WebNotificationService(IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);

        _dispatcher = dispatcher;
        _tap = OnTap;

        _ = SubscribeAsync();
    }

    /// <inheritdoc />
    public bool IsSupported => true;

    /// <inheritdoc />
    public event EventHandler<NotificationActivation>? Activated;

    /// <inheritdoc />
    public async Task<bool> RequestPermissionAsync(CancellationToken cancellationToken = default)
    {
        await WebInterop.Ready.ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            return await WebInterop.RequestNotificationPermission().ConfigureAwait(true);
        }
        catch
        {
            return false;
        }
    }

    /// <inheritdoc />
    public async Task ShowAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        await WebInterop.Ready.ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            WebInterop.ShowNotification(message.Id, message.Title, message.Body, message.Payload, message.Silent);
        }
        catch
        {
            // The Notification API can disappear between the permission check and the call; a page without
            // notifications shows nothing, which is already the best-effort contract of this method.
        }
    }

    /// <inheritdoc />
    public async Task CancelAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        await WebInterop.Ready.ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            WebInterop.CloseNotification(id);
        }
        catch
        {
            // Closing a notification the page no longer owns is not an error: the page may have navigated
            // or the API may have been revoked.
        }
    }

    /// <inheritdoc />
    public async Task CancelAllAsync(CancellationToken cancellationToken = default)
    {
        await WebInterop.Ready.ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            WebInterop.CloseAllNotifications();
        }
        catch
        {
            // Same best-effort close: nothing is left to clear when the page has no Notification API.
        }
    }

    /// <inheritdoc />
    public NotificationActivation? TakeActivation() =>
      _pending.TryDequeue(out var activation) ? activation : null;

    private void OnTap(string id, string? payload)
    {
        var activation = new NotificationActivation(id, string.IsNullOrEmpty(payload) ? null : payload);

        _pending.Enqueue(activation);
        _dispatcher.Post(() => Activated?.Invoke(this, activation));
    }

    private async Task SubscribeAsync()
    {
        try
        {
            await WebInterop.Ready.ConfigureAwait(true);
            WebInterop.SetNotificationHandler(_tap);
        }
        catch
        {
            // A page without the Notification API: the service stays and showing does nothing.
        }
    }
}
