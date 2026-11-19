namespace Keel.Web;

/// <summary>
/// The part of the page bridge that <see cref="Keel.Services.WebNotificationService"/> uses. The real bridge is
/// generated JavaScript interop and exists only in a browser; the test needs the same calls to drive a tap.
/// </summary>
internal static class WebInterop
{
    /// <summary>The handler the service installed, so a test can simulate a tap of the page.</summary>
    public static Action<string, string?>? NotificationHandler { get; private set; }

    /// <summary>The page is always ready: there is no module to import in the test host.</summary>
    public static Task Ready => Task.CompletedTask;

    /// <summary>Asks the page for permission; the stub grants it.</summary>
    /// <returns>Always <c>true</c>.</returns>
    public static Task<bool> RequestNotificationPermission() => Task.FromResult(true);

    /// <summary>Accepts a notification without showing it.</summary>
    /// <param name="id">Identifier of the notification.</param>
    /// <param name="title">Title the user sees.</param>
    /// <param name="body">Text of the notification.</param>
    /// <param name="payload">Data carried back with a tap.</param>
    /// <param name="silent">Whether the notification makes no sound.</param>
    public static void ShowNotification(string id, string title, string? body, string? payload, bool silent)
    {
    }

    /// <summary>Accepts the close request without doing anything.</summary>
    /// <param name="id">Identifier of the notification.</param>
    public static void CloseNotification(string id)
    {
    }

    /// <summary>Accepts the request to close everything.</summary>
    public static void CloseAllNotifications()
    {
    }

    /// <summary>Remembers the handler of a tap, like the page does.</summary>
    /// <param name="handler">Receives the identifier and the payload.</param>
    public static void SetNotificationHandler(Action<string, string?> handler) => NotificationHandler = handler;

    /// <summary>Simulates the tap on a notification in the page.</summary>
    /// <param name="id">Identifier of the notification.</param>
    /// <param name="payload">Data the notification carried.</param>
    public static void RaiseTap(string id, string? payload) =>
      NotificationHandler?.Invoke(id, payload);
}
