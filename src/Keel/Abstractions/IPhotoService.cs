using Keel.Models;

namespace Keel.Abstractions;

/// <summary>
/// Takes a picture with the camera of the device and returns its bytes; the camera application of the platform
/// is the one that shows the viewfinder.
/// </summary>
/// <remarks>
/// <para>
/// The core registers <c>NoopPhotoService</c>, whose <see cref="IsSupported"/> is <c>false</c> and whose
/// <see cref="TakePhotoAsync"/> answers <c>null</c>: an application that references no platform package still
/// calls the port and still runs. The Android and web packages replace it with the platform implementation.
/// </para>
/// <para>
/// A cancelled or refused capture is <c>null</c>, not an exception: the user closed the camera, the device has
/// none, or the platform would not show it. Cancellation of <c>cancellationToken</c> keeps the
/// usual meaning and throws <see cref="OperationCanceledException"/>.
/// </para>
/// </remarks>
public interface IPhotoService
{
    /// <summary>
    /// True when the platform can take a photo; false leaves <see cref="TakePhotoAsync"/> answering <c>null</c>
    /// without doing anything.
    /// </summary>
    bool IsSupported { get; }

    /// <summary>
    /// Opens the camera of the platform and waits for the picture.
    /// </summary>
    /// <param name="cancellationToken">Stops waiting for the user and the camera.</param>
    /// <returns>The picture, or <c>null</c> when the user cancelled or the platform refused.</returns>
    Task<PhotoResult?> TakePhotoAsync(CancellationToken cancellationToken = default);
}
