using Keel.Abstractions;

using Keel.Models;

namespace Keel.Services;

/// <summary>
/// <see cref="IShareService"/> of a platform without a share action: the core and the desktop.
/// <see cref="IsSupported"/> is <c>false</c> and every request answers <see cref="ShareResult.Declined"/>, so a
/// screen keeps working and can ask whether sharing makes sense before it draws a button.
/// </summary>
public sealed class NoopShareService : IShareService, IKeelDefault
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public Task<ShareResult> ShareAsync(ShareRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(ShareResult.Declined);
    }
}
