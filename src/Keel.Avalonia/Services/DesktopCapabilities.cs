using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// What the desktop implementation of Keel can do: a link goes to the shell, the clipboard is the system one
/// and a file is picked through the storage provider. Sharing, notifications and the camera belong to a platform
/// head, so a desktop application does not offer them.
/// </summary>
public sealed class DesktopCapabilities : ICapabilityService
{
    /// <inheritdoc />
    public Capability Supported => Capability.OpenLink | Capability.Clipboard | Capability.PickFiles;
}
