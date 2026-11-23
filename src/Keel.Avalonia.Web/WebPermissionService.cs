using Keel.Abstractions;
using Keel.Models;
using Keel.Web;

namespace Keel.Services;

/// <summary>
/// <see cref="IPermissionService"/> of the browser: notifications through the Permissions API of the page, and
/// no request at all for the camera and the microphone.
/// </summary>
/// <remarks>
/// <para>
/// The page asks for notifications once, and a refusal it remembers answers <see cref="PermissionResult.PermanentlyDenied"/>:
/// the browser shows the dialog again only after the user changes the setting of the site, which is exactly what
/// the state <c>denied</c> means. A state of <c>prompt</c> means nobody has asked yet, so the service asks, and a
/// refusal of that dialog is permanent for the same reason.
/// </para>
/// <para>
/// The camera and the microphone are <see cref="PermissionResult.NotSupported"/>: a page has no request that
/// grants them before use. The dialog appears while <c>getUserMedia</c> runs, and its answer is the stream or the
/// exception of that call — a separate request here would promise a state the page does not have.
/// </para>
/// </remarks>
public sealed class WebPermissionService : PermissionServiceBase, IKeelDefault
{
    /// <inheritdoc />
    protected override async Task<PermissionResult> RequestOneAsync(
      Capability capability,
      CancellationToken cancellationToken)
    {
        if (capability is Capability.Microphone or Capability.Camera)
        {
            return PermissionResult.NotSupported;
        }

        if (capability != Capability.Notifications)
        {
            return PermissionResult.Granted;
        }

        await WebInterop.Ready.ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            if (PermissionResults.FromWebPermissionState(await WebInterop.NotificationPermissionState().ConfigureAwait(true))
              is { } known)
            {
                return known;
            }

            return await WebInterop.RequestNotificationPermission().ConfigureAwait(true)
              ? PermissionResult.Granted
              : PermissionResult.PermanentlyDenied;
        }
        catch
        {
            return PermissionResult.NotSupported;
        }
    }
}
