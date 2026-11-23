using Keel.Abstractions;

using Keel.Models;

namespace Keel.Services;

/// <summary>
/// The decisions every implementation of <see cref="IShareService"/> makes the same way, kept in the core
/// because a platform package cannot be compiled on every machine that builds the application.
/// </summary>
public static class ShareResults
{
    /// <summary>Status the page of the web head reports when the share action succeeded.</summary>
    public const string SharedStatus = "shared";

    /// <summary>Status the page of the web head reports when the user closed the share action.</summary>
    public const string CancelledStatus = "cancelled";

    /// <summary>Status the page of the web head reports when it could not show the share action.</summary>
    public const string DeclinedStatus = "declined";

    /// <summary>
    /// Turns the status of a page into a result: an unknown or empty status is a refusal, because the share
    /// action did not run.
    /// </summary>
    /// <param name="status">One of <see cref="SharedStatus"/>, <see cref="CancelledStatus"/> or <see cref="DeclinedStatus"/>.</param>
    /// <returns>The result the page reported.</returns>
    public static ShareResult FromWebStatus(string? status) => status switch
    {
        SharedStatus => ShareResult.Shared,
        CancelledStatus => ShareResult.Cancelled,
        _ => ShareResult.Declined,
    };
}
