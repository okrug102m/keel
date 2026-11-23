using Keel.Abstractions;

using Keel.Models;

namespace Keel.Services;

/// <summary>
/// What the desktop implementation of Keel can do: a link goes to the shell, the clipboard is the system one
/// and a file is picked through the storage provider. Sharing, notifications and the camera belong to a platform
/// head, so a desktop application does not offer them.
/// </summary>
/// <remarks>
/// The share and camera ports are registered in the core as <c>NoopShareService</c> and <c>NoopPhotoService</c>,
/// whose <c>IsSupported</c> is <c>false</c>: a screen that calls them keeps working and gets a refusal, and
/// <c>VisibleWhen.Capability="Share"</c> or <c>"TakePhoto"</c> keeps the control hidden.
/// </remarks>
public sealed class DesktopCapabilities : ICapabilityService, IKeelDefault
{
    /// <inheritdoc />
    public Capability Supported => Capability.OpenLink | Capability.Clipboard | Capability.PickFiles;
}
