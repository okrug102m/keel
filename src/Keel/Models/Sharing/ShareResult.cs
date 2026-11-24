namespace Keel.Models.Sharing;

/// <summary>
/// What the platform did with a <see cref="Keel.Models.Sharing.ShareRequest"/>.
/// </summary>
public enum ShareResult
{
    /// <summary>The platform accepted the request and showed its share action.</summary>
    Shared = 0,

    /// <summary>The platform has no share action for the request, or the application may not use it.</summary>
    Declined = 1,

    /// <summary>The user closed the share action without choosing a target.</summary>
    Cancelled = 2,
}
