using Keel.Abstractions;

using Keel.Models;

namespace Keel.Services;

/// <summary>
/// <see cref="IPermissionService"/> of the desktop: nothing is asked, so every capability is already allowed.
/// </summary>
/// <remarks>
/// The systems Keel runs on hand a device to an application without a dialog of their own: a camera is a file
/// on Linux and a driver on Windows, and macOS asks once at the first use of a framework that opens it, not
/// through a call of this port. Saying <see cref="PermissionResult.Granted"/> is therefore honest — there is no
/// state of a refusal for the application to handle, and a screen treats the desktop like a platform the user
/// already agreed with.
/// </remarks>
public sealed class DesktopPermissionService : PermissionServiceBase, IKeelDefault
{
    /// <inheritdoc />
    protected override Task<PermissionResult> RequestOneAsync(
      Capability capability,
      CancellationToken cancellationToken) =>
      Task.FromResult(PermissionResult.Granted);
}
