using Keel.Abstractions;

using Keel.Models;

namespace Keel.Services;

/// <summary>
/// The part every platform implementation of <see cref="IPhotoService"/> shares: an unsupported platform, a
/// user who closed the camera and a platform that throws all answer <c>null</c>, so a refused capture is never an
/// exception.
/// </summary>
/// <remarks>
/// Cancellation keeps the usual meaning: a cancelled <see cref="CancellationToken"/> throws
/// <see cref="OperationCanceledException"/> instead of being reported as a cancelled capture.
/// </remarks>
public abstract class PhotoServiceBase : IPhotoService
{
    /// <inheritdoc />
    public abstract bool IsSupported { get; }

    /// <inheritdoc />
    public async Task<PhotoResult?> TakePhotoAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsSupported)
        {
            return null;
        }

        try
        {
            return await TakePhotoCoreAsync(cancellationToken).ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception)
        {
            // No camera application, a permission the user revoked, a page that blocked the file dialog: the
            // caller gets the same answer for all of them.
            return null;
        }
    }

    /// <summary>
    /// Opens the camera of the platform and waits for the picture; called only when <see cref="IsSupported"/> is
    /// <c>true</c> and the token is not cancelled.
    /// </summary>
    /// <param name="cancellationToken">Stops waiting for the user and the camera.</param>
    /// <returns>The picture, or <c>null</c> when the user cancelled.</returns>
    protected abstract Task<PhotoResult?> TakePhotoCoreAsync(CancellationToken cancellationToken);
}
