namespace Keel.Models.Permissions;

/// <summary>
/// The answer to a request for a runtime permission: the three states of the answer of the user plus the one of
/// a platform that has nothing to ask.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Denied"/> and <see cref="PermanentlyDenied"/> differ in what the application can do next. A denial
/// may be retried with the dialog of the system; a permanent one cannot, and the application either explains
/// which setting the user has to change or keeps working without the feature. A single boolean loses exactly
/// that difference, and a screen with one offers a "Try again" button that never shows anything.
/// </para>
/// <para>
/// <see cref="NotSupported"/> is not a refusal: the platform has no request for that capability. A page cannot
/// ask for the camera before <c>getUserMedia</c>, and a desktop has nothing to grant for the clipboard.
/// </para>
/// </remarks>
public enum PermissionResult
{
    /// <summary>The platform allows the capability now.</summary>
    Granted,

    /// <summary>The user refused; asking again may show the dialog of the system.</summary>
    Denied,

    /// <summary>The user refused for good; only the settings of the system can change it.</summary>
    PermanentlyDenied,

    /// <summary>The platform has no such request, and this answer cannot be turned into a permission.</summary>
    NotSupported,
}
