
namespace Keel.Abstractions.Services;

/// <summary>
/// Hands a text, a link or a file to another application: the share sheet of a phone and the share dialog of a
/// browser.
/// </summary>
/// <remarks>
/// <para>
/// The core registers <c>NoopShareService</c>, whose <see cref="IsSupported"/> is <c>false</c> and whose
/// <see cref="ShareAsync"/> answers <see cref="Keel.Models.Sharing.ShareResult.Declined"/>: an application that references no
/// platform package still calls the port and still runs. The Android and web packages replace it with the
/// platform implementation; the desktop has nothing to replace and keeps the stub.
/// </para>
/// <para>
/// A refusal is an answer, not an exception: an application that cannot find a target, or a page that the user
/// hides the dialog from, reports <see cref="Keel.Models.Sharing.ShareResult.Declined"/>. Cancellation of
/// <c>cancellationToken</c> keeps the usual meaning and throws
/// <see cref="OperationCanceledException"/>; the user closing the share dialog is
/// <see cref="Keel.Models.Sharing.ShareResult.Cancelled"/>.
/// </para>
/// </remarks>
public interface IShareService
{
    /// <summary>
    /// True when the platform has a share action; false leaves <see cref="ShareAsync"/> answering
    /// <see cref="Keel.Models.Sharing.ShareResult.Declined"/> without doing anything.
    /// </summary>
    bool IsSupported { get; }

    /// <summary>
    /// Shows the share action of the platform for <paramref name="request"/>.
    /// </summary>
    /// <param name="request">What to hand over: text, a link, a file or any combination of them.</param>
    /// <param name="cancellationToken">Stops waiting for the platform.</param>
    /// <returns>
    /// <see cref="Keel.Models.Sharing.ShareResult.Shared"/> when the platform accepted the request,
    /// <see cref="Keel.Models.Sharing.ShareResult.Cancelled"/> when the user closed the dialog and
    /// <see cref="Keel.Models.Sharing.ShareResult.Declined"/> when the platform could not show it.
    /// </returns>
    Task<ShareResult> ShareAsync(ShareRequest request, CancellationToken cancellationToken = default);
}
