using System.Globalization;
using AvaloniaApp.Services;
using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.Models;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// The screen of the web head: the ports a page has and the ones it does not. Everything here runs on the same
/// controls as the desktop sections; only what lies behind them is a browser.
/// </summary>
[View(typeof(WebView))]
[Route("web")]
public partial class WebViewModel : ViewModel
{
    private const string VisitsKey = "demo.visits";

    private readonly IWebStorage _storage;
    private readonly INotificationService _notifications;
    private readonly IWindowService _windows;
    private readonly IOverlayService _overlays;
    private readonly IDialogService _dialogs;
    private readonly EventHandler<NotificationActivation> _tapped;

    /// <summary>Creates the screen over the ports the web layer registered.</summary>
    /// <param name="storage">Storage of the page, which survives a reload of the tab.</param>
    /// <param name="notifications">Notifications of the page and the tap that returns to it.</param>
    /// <param name="windows">Separate windows; a page has none.</param>
    /// <param name="overlays">Overlays of the root, which replace a window here.</param>
    /// <param name="dialogs">Dialogs of the application, drawn by the host the platform registered.</param>
    /// <param name="capabilities">What this build of the application can do.</param>
    public WebViewModel(
      IWebStorage storage,
      INotificationService notifications,
      IWindowService windows,
      IOverlayService overlays,
      IDialogService dialogs,
      ICapabilityService capabilities)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(overlays);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(capabilities);

        _storage = storage;
        _notifications = notifications;
        _windows = windows;
        _overlays = overlays;
        _dialogs = dialogs;
        _tapped = OnNotificationTapped;

        _notifications.Activated += _tapped;

        HasWindows = windows.IsSupported;
        HasNotifications = notifications.IsSupported;
        Capabilities = Strings.Format("L0381", capabilities.Supported);

        _ = LoadVisitsAsync();
    }

    /// <summary>How many times this tab opened the section; the value lives in localStorage.</summary>
    [Observable]
    public partial int Visits { get; set; }

    /// <summary>What the last action did.</summary>
    [Observable]
    public partial string? Status { get; set; }

    /// <summary>Features the build declared, as the demo shows them.</summary>
    [Observable]
    public partial string? Capabilities { get; set; }

    /// <summary>Whether the platform has separate windows; false in a page.</summary>
    [Observable]
    public partial bool HasWindows { get; set; }

    /// <summary>Whether the platform can show notifications; true in a page that has the API.</summary>
    [Observable]
    public partial bool HasNotifications { get; set; }

    /// <summary>Asks for the permission once and shows a notification; the tap comes back as an activation.</summary>
    [Command]
    private async Task NotifyAsync(CancellationToken cancellationToken)
    {
        if (!await _notifications.RequestPermissionAsync(cancellationToken).ConfigureAwait(true))
        {
            Status = Strings.Get("L0373");

            return;
        }

        await _notifications
          .ShowAsync(
            new NotificationMessage(
              "keel.web.demo",
              "Keel",
              Strings.Get("L0374"),
              Payload: "chat"),
            cancellationToken)
          .ConfigureAwait(true);

        Status = Strings.Get("L0374");
    }

    /// <summary>Drops the value the page kept, so the counter starts over.</summary>
    [Command]
    private async Task ResetVisitsAsync(CancellationToken cancellationToken)
    {
        await _storage.RemoveAsync(VisitsKey, cancellationToken).ConfigureAwait(true);

        Visits = 0;
        Status = Strings.Get("L0372");
    }

    /// <summary>Opens an overlay: the back button of the tab closes it instead of leaving the page.</summary>
    [Command]
    private async Task OpenOverlayAsync(CancellationToken cancellationToken)
    {
        await _overlays
          .ShowAsync<CallOverlayViewModel, object>(
            new OverlayOptions
            {
                Placement = OverlayPlacement.BottomRight,
                Width = 300,
                Height = 170,
                Draggable = true,
            },
            cancellationToken)
          .ConfigureAwait(true);

        Status = Strings.Get("L0367");
    }

    /// <summary>
    /// Asks for a separate window. A page has none, so the service refuses before it creates one, and the screen
    /// reports it instead of letting the exception reach the framework.
    /// </summary>
    [Command]
    private async Task TryWindowAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _windows
              .ShowAsync<AboutViewModel>(new WindowOptions { Width = 420, Height = 260 }, cancellationToken)
              .ConfigureAwait(true);

            Status = Strings.Get("L0369");
        }
        catch (NotSupportedException)
        {
            Status = Strings.Get("L0369");
        }
    }

    /// <summary>Opens a dialog through the dialog service: the host of the web draws it as an overlay.</summary>
    [Command]
    private async Task ShowDialogAsync(CancellationToken cancellationToken)
    {
        var result = await _dialogs
          .ShowAsync<GreetingDialogViewModel, string>(cancellationToken)
          .ConfigureAwait(true);

        Status = result is null ? Strings.Get("L0065") : Strings.Format("L2008", result);
    }

    /// <inheritdoc />
    public override void OnDestroy()
    {
        _notifications.Activated -= _tapped;

        base.OnDestroy();
    }

    private void OnNotificationTapped(object? sender, NotificationActivation activation)
    {
        Status = Strings.Format("L0375", activation.Payload ?? activation.Id);
    }

    private async Task LoadVisitsAsync()
    {
        try
        {
            var saved = await _storage.GetAsync(VisitsKey).ConfigureAwait(true);
            var visits = int.TryParse(saved, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
              ? value + 1
              : 1;

            Visits = visits;

            await _storage
              .SetAsync(VisitsKey, visits.ToString(CultureInfo.InvariantCulture))
              .ConfigureAwait(true);

            Status = Strings.Format("L0371", visits);
        }
        catch
        {
            Visits = 1;
        }
    }
}
