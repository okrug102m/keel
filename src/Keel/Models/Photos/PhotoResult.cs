namespace Keel.Models.Photos;

/// <summary>
/// A picture taken with the camera of the device: its bytes and the type a viewer or an upload needs.
/// </summary>
/// <param name="Bytes">Content of the picture, encoded as <paramref name="ContentType"/> says.</param>
/// <param name="ContentType">MIME type, for example <c>image/jpeg</c> or <c>image/png</c>.</param>
public sealed record PhotoResult(ReadOnlyMemory<byte> Bytes, string ContentType);
