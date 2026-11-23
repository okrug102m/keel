using Keel.Abstractions;
using Keel.Models;
using Keel.Web;

namespace Keel.Services;

/// <summary>
/// <see cref="IShareService"/> of the browser: <c>navigator.share</c>, which opens the share sheet of the system
/// or the dialog of the browser.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="IsSupported"/> is honest about the two static conditions: the page is a secure context and the
/// browser has <c>navigator.share</c>. The third condition — a user gesture — belongs to the call, so a share
/// started without one answers <see cref="ShareResult.Declined"/> rather than appearing to work.
/// </para>
/// <para>
/// The browser reports the user closing the sheet as <c>AbortError</c>, which becomes
/// <see cref="ShareResult.Cancelled"/>; every other refusal, including a browser that does not allow files, is
/// <see cref="ShareResult.Declined"/>.
/// </para>
/// </remarks>
public sealed class WebShareService : ShareServiceBase, IKeelDefault
{
    /// <inheritdoc />
    public override bool IsSupported => WebFeatures.CanShare;

    /// <inheritdoc />
    protected override async Task<ShareResult> ShareCoreAsync(
      ShareRequest request,
      CancellationToken cancellationToken)
    {
        await WebInterop.Ready.ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();

        var file = request.File;

        var status = await WebInterop.Share(
          request.Text,
          request.Title,
          request.Link?.ToString(),
          file?.Name,
          file?.ContentType,
          file is null ? null : Convert.ToBase64String(file.Bytes.Span)).ConfigureAwait(true);

        return ShareResults.FromWebStatus(status);
    }
}
