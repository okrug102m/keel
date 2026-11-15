using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// What an Avalonia application in a browser can do: a link opens in a tab, the clipboard is the one of the
/// page and a file is picked through the file dialog of the browser. A phone shares and takes a photo; the page
/// does not.
/// </summary>
public sealed class WebCapabilities : ICapabilityService
{
    /// <inheritdoc />
    public Capability Supported =>
      Capability.OpenLink | Capability.Clipboard | Capability.PickFiles | Capability.Notifications;
}
