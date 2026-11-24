using System.Runtime.InteropServices.JavaScript;
using System.Text;
using System.Text.Json;


namespace Keel.Web.Interop;

/// <summary>
/// The bridge between the framework and the page: storage, the history of the tab, the network state and Web
/// Notifications.
/// </summary>
/// <remarks>
/// <para>
/// The module is imported once, on the first call, and every member waits for it through <see cref="Ready"/>.
/// A call made before the module is there does not fail and does not block the UI thread: it waits for the same
/// import the first one started.
/// </para>
/// <para>
/// The delegates passed to the page are kept alive by the services that own them; the page holds a reference to
/// the .NET function, so the object must stay reachable for the lifetime of the application.
/// </para>
/// </remarks>
internal static partial class WebInterop
{
    private const string ModuleName = "keel";

    /// <summary>Address of the module: the source compiled into the assembly, as a data URL.</summary>
    private static readonly string ModuleUrl =
      "data:text/javascript;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(WebModule.Source));

    private static readonly object Gate = new();
    private static Task? _module;

    /// <summary>Completes when the module of the page is imported; the first call starts the import.</summary>
    internal static Task Ready
    {
        get
        {
            lock (Gate)
            {
                return _module ??= JSHost.ImportAsync(ModuleName, ModuleUrl);
            }
        }
    }

    /// <summary>Value stored under the key, or <c>null</c> when the page has none.</summary>
    internal static string? GetItem(string key) => GetItemCore(key);

    /// <summary>Stores the value under the key; <c>false</c> when the page refused to keep it.</summary>
    internal static bool SetItem(string key, string value) => SetItemCore(key, value);

    /// <summary>Removes the value stored under the key.</summary>
    internal static void RemoveItem(string key) => RemoveItemCore(key);

    /// <summary>Whether the page exposes <c>crypto.subtle</c>; call it after <see cref="Ready"/>.</summary>
    internal static bool HasSubtleCrypto() => HasSubtleCryptoCore();

    /// <summary>Encrypts the text for the key with WebCrypto; <c>null</c> when the page cannot protect it.</summary>
    internal static Task<string?> EncryptSecret(string key, string text) => EncryptSecretCore(key, text);

    /// <summary>Decrypts the payload of the key; <c>null</c> when it cannot be recovered.</summary>
    internal static Task<string?> DecryptSecret(string key, string payload) => DecryptSecretCore(key, payload);

    /// <summary>Keys the page keeps for the application; a page without a store answers with none.</summary>
    internal static IReadOnlyList<string> Keys()
    {
        try
        {
            using var document = JsonDocument.Parse(KeysCore());
            List<string> keys = [];

            if (document.RootElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var element in document.RootElement.EnumerateArray())
                {
                    if (element.ValueKind == JsonValueKind.String)
                    {
                        keys.Add(element.GetString()!);
                    }
                }
            }

            return keys;
        }
        catch (JsonException)
        {
            return [];
        }
    }

    /// <summary>Asks the page for permission to show notifications; a refusal is an answer, not an error.</summary>
    internal static Task<bool> RequestNotificationPermission() => RequestPermissionCore();

    /// <summary>State of the notification permission before the dialog; empty when the page has no such API.</summary>
    internal static Task<string> NotificationPermissionState() => NotificationPermissionStateCore();

    /// <summary>Shows the notification through the page; a page without support ignores the call.</summary>
    internal static void ShowNotification(string id, string title, string? body, string? payload, bool silent) =>
      ShowNotificationCore(id, title, body, payload, silent);

    /// <summary>Closes the notification with the identifier; an unknown one is ignored.</summary>
    internal static void CloseNotification(string id) => CloseNotificationCore(id);

    /// <summary>Closes every notification the application has shown.</summary>
    internal static void CloseAllNotifications() => CloseAllNotificationsCore();

    /// <summary>Starts listening to the back button of the tab; the page decides what a step means.</summary>
    internal static void EnableBack(Func<bool> handler) => EnableBackCore(handler);

    /// <summary>Receives the tap on a notification: identifier first, payload second.</summary>
    internal static void SetNotificationHandler(Action<string, string?> handler) => SetNotificationHandlerCore(handler);

    /// <summary>Whether the page has a network; call it after <see cref="Ready"/>, because the module answers.</summary>
    internal static bool IsOnline() => IsOnlineCore();

    /// <summary>Starts listening to the <c>online</c> and <c>offline</c> events of the page.</summary>
    internal static void EnableConnectivity(Action<bool> handler) => EnableConnectivityCore(handler);

    /// <summary>Stops listening: the page keeps no reference to the .NET handler.</summary>
    internal static void DisableConnectivity() => DisableConnectivityCore();

    /// <summary>Shows the share action of the page; the status is <c>shared</c>, <c>cancelled</c> or <c>declined</c>.</summary>
    internal static Task<string> Share(
      string? text,
      string? title,
      string? link,
      string? fileName,
      string? contentType,
      string? bytesBase64) =>
      ShareCore(text, title, link, fileName, contentType, bytesBase64);

    /// <summary>Opens the camera input of the page; a data URL of the picture, or an empty string when cancelled.</summary>
    internal static Task<string> TakePhoto() => TakePhotoCore();

    [JSImport("getItem", ModuleName)]
    private static partial string? GetItemCore(string key);

    [JSImport("setItem", ModuleName)]
    private static partial bool SetItemCore(string key, string value);

    [JSImport("removeItem", ModuleName)]
    private static partial void RemoveItemCore(string key);

    [JSImport("keys", ModuleName)]
    private static partial string KeysCore();

    [JSImport("hasSubtleCrypto", ModuleName)]
    private static partial bool HasSubtleCryptoCore();

    [JSImport("encryptSecret", ModuleName)]
    private static partial Task<string?> EncryptSecretCore(string key, string text);

    [JSImport("decryptSecret", ModuleName)]
    private static partial Task<string?> DecryptSecretCore(string key, string payload);

    [JSImport("requestNotificationPermission", ModuleName)]
    private static partial Task<bool> RequestPermissionCore();

    [JSImport("notificationPermissionState", ModuleName)]
    private static partial Task<string> NotificationPermissionStateCore();

    [JSImport("showNotification", ModuleName)]
    private static partial void ShowNotificationCore(string id, string title, string? body, string? payload, bool silent);

    [JSImport("closeNotification", ModuleName)]
    private static partial void CloseNotificationCore(string id);

    [JSImport("closeAllNotifications", ModuleName)]
    private static partial void CloseAllNotificationsCore();

    [JSImport("enableBack", ModuleName)]
    private static partial void EnableBackCore([JSMarshalAs<JSType.Function<JSType.Boolean>>] Func<bool> handler);

    [JSImport("setNotificationHandler", ModuleName)]
    private static partial void SetNotificationHandlerCore(
      [JSMarshalAs<JSType.Function<JSType.String, JSType.String>>] Action<string, string?> handler);

    [JSImport("isOnline", ModuleName)]
    private static partial bool IsOnlineCore();

    [JSImport("enableConnectivity", ModuleName)]
    private static partial void EnableConnectivityCore(
      [JSMarshalAs<JSType.Function<JSType.Boolean>>] Action<bool> handler);

    [JSImport("disableConnectivity", ModuleName)]
    private static partial void DisableConnectivityCore();

    [JSImport("share", ModuleName)]
    private static partial Task<string> ShareCore(
      string? text,
      string? title,
      string? link,
      string? fileName,
      string? contentType,
      string? bytesBase64);

    [JSImport("takePhoto", ModuleName)]
    private static partial Task<string> TakePhotoCore();
}
