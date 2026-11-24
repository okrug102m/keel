


namespace Keel.Services.Sharing;

/// <summary>
/// The part every platform implementation of <see cref="Keel.Abstractions.Services.IShareService"/> shares: an unsupported platform and a
/// platform that throws both answer <see cref="Keel.Models.Sharing.ShareResult.Declined"/>, so the contract never throws for a
/// refusal and the same screen runs on every head.
/// </summary>
/// <remarks>
/// Cancellation keeps the usual meaning: a cancelled <see cref="CancellationToken"/> throws
/// <see cref="OperationCanceledException"/> instead of being reported as a refusal. A head reports the user
/// closing the share sheet as <see cref="Keel.Models.Sharing.ShareResult.Cancelled"/> itself, because only the platform knows the
/// difference.
/// </remarks>
public abstract class ShareServiceBase : IShareService
{
    /// <inheritdoc />
    public abstract bool IsSupported { get; }

    /// <inheritdoc />
    public async Task<ShareResult> ShareAsync(ShareRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsSupported)
        {
            return ShareResult.Declined;
        }

        try
        {
            return await ShareCoreAsync(request, cancellationToken).ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // A platform that cannot show its action — no target, a page that refuses, an activity that is gone —
            // is a refusal the caller handles, not an exception it has to guard against.
            return ShareResult.Declined;
        }
    }

    /// <summary>
    /// Shows the share action of the platform; called only when <see cref="IsSupported"/> is <c>true</c> and the
    /// token is not cancelled.
    /// </summary>
    /// <param name="request">Validated request to hand over.</param>
    /// <param name="cancellationToken">Stops waiting for the platform.</param>
    /// <returns>What the platform did with the request.</returns>
    protected abstract Task<ShareResult> ShareCoreAsync(
      ShareRequest request,
      CancellationToken cancellationToken);
}
