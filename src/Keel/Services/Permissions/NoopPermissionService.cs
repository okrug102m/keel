
namespace Keel.Services.Permissions;

/// <summary>
/// <see cref="Keel.Abstractions.Services.IPermissionService"/> of a platform that has no request at all: the core. Everything except
/// <see cref="Keel.Models.Platform.Capability.None"/> answers <see cref="Keel.Models.Permissions.PermissionResult.NotSupported"/>, so an application that
/// asks still runs and learns that this build cannot obtain the permission.
/// </summary>
/// <remarks>
/// It is the same argument as <see cref="Keel.Services.Notifications.NoopNotificationService"/>: the container has an answer for every
/// question the framework declares, and a platform package replaces the answer instead of requiring the call to
/// be guarded by a <c>GetService</c> that may return <c>null</c>.
/// </remarks>
public sealed class NoopPermissionService : IPermissionService, IKeelDefault
{
    /// <inheritdoc />
    public Task<PermissionResult> RequestAsync(
      Capability capability,
      CancellationToken cancellationToken = default) =>
      Task.FromResult(capability == Capability.None
        ? PermissionResult.Granted
        : PermissionResult.NotSupported);
}
