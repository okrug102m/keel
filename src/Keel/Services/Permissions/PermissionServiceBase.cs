


namespace Keel.Services.Permissions;

/// <summary>
/// The part every platform implementation of <see cref="Keel.Abstractions.Services.IPermissionService"/> shares: a set of flags is asked
/// one capability at a time and combined into the worst answer.
/// </summary>
/// <remarks>
/// <para>
/// A request stops early at <see cref="Keel.Models.Permissions.PermissionResult.PermanentlyDenied"/> and at
/// <see cref="Keel.Models.Permissions.PermissionResult.NotSupported"/>: both can only get worse, and a second dialog the user cannot
/// answer is worse than no dialog. <see cref="Keel.Models.Permissions.PermissionResult.Denied"/> does not stop the request — the other
/// capability may still be granted, and the combined answer reports the refusal anyway.
/// </para>
/// <para>
/// A platform whose system dialog accepts several permissions at once overrides
/// <see cref="RequestAsync(Capability, CancellationToken)"/> instead of asking them in turn; Android is such a
/// head. Everything else implements <see cref="RequestOneAsync"/>.
/// </para>
/// </remarks>
public abstract class PermissionServiceBase : IPermissionService
{
    /// <inheritdoc />
    public async Task<PermissionResult> RequestAsync(
      Capability capability,
      CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var result = PermissionResult.Granted;

        foreach (var single in PermissionResults.Split(capability))
        {
            result = PermissionResults.Combine(
              result,
              await RequestOneAsync(single, cancellationToken).ConfigureAwait(true));

            if (result is PermissionResult.PermanentlyDenied or PermissionResult.NotSupported)
            {
                break;
            }
        }

        return result;
    }

    /// <summary>
    /// Asks for one capability; called once per flag of the request.
    /// </summary>
    /// <param name="capability">Exactly one flag, never <see cref="Keel.Models.Platform.Capability.None"/>.</param>
    /// <param name="cancellationToken">Stops waiting for the dialog of the system.</param>
    /// <returns>What the platform and the user allowed for this flag.</returns>
    protected abstract Task<PermissionResult> RequestOneAsync(
      Capability capability,
      CancellationToken cancellationToken);
}
