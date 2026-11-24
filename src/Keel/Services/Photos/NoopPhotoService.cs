
namespace Keel.Services.Photos;

/// <summary>
/// <see cref="Keel.Abstractions.Services.IPhotoService"/> of a platform without a camera: the core and the desktop.
/// <see cref="IsSupported"/> is <c>false</c> and every capture answers <c>null</c>, so a screen keeps working and
/// can ask whether the camera exists before it draws a button.
/// </summary>
public sealed class NoopPhotoService : IPhotoService, IKeelDefault
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public Task<PhotoResult?> TakePhotoAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult<PhotoResult?>(null);
    }
}
