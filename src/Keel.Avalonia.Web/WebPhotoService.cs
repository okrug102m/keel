using Keel.Abstractions;
using Keel.Models;
using Keel.Web;

namespace Keel.Services;

/// <summary>
/// <see cref="IPhotoService"/> of the browser: an <c>&lt;input type="file" accept="image/*" capture&gt;</c>
/// created by the page, which the phone turns into its camera and the desktop into a file dialog.
/// </summary>
/// <remarks>
/// <para>
/// The picture comes back as a data URL, because the bytes of a <c>File</c> are not readable without an
/// asynchronous read anyway and one string crosses the bridge. A user who closes the dialog leaves an empty
/// string, which <see cref="PhotoResults.FromDataUrl"/> turns into <c>null</c>; so does a value the page could
/// not read.
/// </para>
/// <para>
/// The file input needs no secure context, but a browser may block the click when the call lost the user gesture
/// — after a long wait, for example — and then the capture answers <c>null</c> like any other refusal.
/// </para>
/// </remarks>
public sealed class WebPhotoService : PhotoServiceBase, IKeelDefault
{
    /// <inheritdoc />
    public override bool IsSupported => WebFeatures.CanTakePhoto;

    /// <inheritdoc />
    protected override async Task<PhotoResult?> TakePhotoCoreAsync(CancellationToken cancellationToken)
    {
        await WebInterop.Ready.ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();

        return PhotoResults.FromDataUrl(await WebInterop.TakePhoto().ConfigureAwait(true));
    }
}
