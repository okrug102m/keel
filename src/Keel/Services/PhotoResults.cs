using Keel.Abstractions;

using Keel.Models;

namespace Keel.Services;

/// <summary>
/// The reading every implementation of <see cref="IPhotoService"/> that receives a data URL makes the same way:
/// a page hands the picture back as <c>data:image/jpeg;base64,...</c>, and a cancelled capture as an empty
/// string.
/// </summary>
/// <remarks>
/// The logic lives in the core because the web package cannot be compiled on every machine that builds the
/// application, and a malformed answer must be the same <c>null</c> on every head.
/// </remarks>
public static class PhotoResults
{
    private const string Prefix = "data:";
    private const string Base64Marker = ";base64,";

    /// <summary>
    /// Reads a data URL of a picture.
    /// </summary>
    /// <param name="dataUrl">
    /// <c>data:&lt;content type&gt;;base64,&lt;payload&gt;</c>, or an empty value when the user cancelled.
    /// </param>
    /// <returns>The picture, or <c>null</c> when the value is empty or is not a base64 data URL.</returns>
    public static PhotoResult? FromDataUrl(string? dataUrl)
    {
        if (string.IsNullOrEmpty(dataUrl) || !dataUrl.StartsWith(Prefix, StringComparison.Ordinal))
        {
            return null;
        }

        var marker = dataUrl.IndexOf(Base64Marker, Prefix.Length, StringComparison.Ordinal);

        if (marker <= Prefix.Length)
        {
            return null;
        }

        var contentType = dataUrl[Prefix.Length..marker];
        var payloadStart = marker + Base64Marker.Length;

        if (payloadStart >= dataUrl.Length)
        {
            return null;
        }

        try
        {
            return new PhotoResult(Convert.FromBase64String(dataUrl[payloadStart..]), contentType);
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
