


namespace Keel.Services.Permissions;

/// <summary>
/// The decisions every implementation of <see cref="Keel.Abstractions.Services.IPermissionService"/> makes the same way: what a request
/// for several capabilities means, what the answer of the dialog means and what the state of a browser means.
/// </summary>
/// <remarks>
/// The logic lives in the core because the platform packages cannot be compiled on every machine that builds
/// the application, and a wrong mapping is the same defect on a phone, in a page and in an iOS head.
/// </remarks>
public static class PermissionResults
{
    /// <summary>
    /// Splits a set of flags into the single capabilities it asks about, in the declaration order of
    /// <see cref="Keel.Models.Platform.Capability"/>; <see cref="Keel.Models.Platform.Capability.None"/> gives nothing.
    /// </summary>
    /// <param name="capability">Set a screen asks for.</param>
    /// <returns>One value per flag, without combinations.</returns>
    public static IEnumerable<Capability> Split(Capability capability)
    {
        foreach (var single in Enum.GetValues<Capability>())
        {
            if (single != Capability.None && (capability & single) == single)
            {
                yield return single;
            }
        }
    }

    /// <summary>
    /// Combines two answers into the one a request for both deserves: the worst of them, because a granted
    /// capability does not make up for a refused one.
    /// </summary>
    /// <param name="first">Answer to one capability.</param>
    /// <param name="second">Answer to another capability.</param>
    /// <returns>The more restrictive answer.</returns>
    public static PermissionResult Combine(PermissionResult first, PermissionResult second) =>
      Rank(first) >= Rank(second) ? first : second;

    /// <summary>
    /// Turns the answer of the dialog of the system into a result.
    /// </summary>
    /// <param name="granted">Whether the user allowed the capability.</param>
    /// <param name="canAskAgain">
    /// Whether the system would show the dialog again; <c>false</c> after a refusal it remembers, which is what
    /// Android reports through <c>ShouldShowRequestPermissionRationale</c> and what iOS and a page report after
    /// any refusal.
    /// </param>
    /// <returns>The state the application sees.</returns>
    public static PermissionResult FromAnswer(bool granted, bool canAskAgain)
    {
        if (granted)
        {
            return PermissionResult.Granted;
        }

        return canAskAgain ? PermissionResult.Denied : PermissionResult.PermanentlyDenied;
    }

    /// <summary>
    /// Reads the state of a permission in a page, as the Permissions API reports it before the dialog is shown.
    /// </summary>
    /// <param name="state">
    /// <c>granted</c>, <c>denied</c>, <c>prompt</c> or <c>default</c>; an empty or unknown value means a page
    /// without the API.
    /// </param>
    /// <returns>
    /// The answer, or <c>null</c> when the page has not decided yet and the caller has to show the dialog;
    /// <see cref="Keel.Models.Permissions.PermissionResult.NotSupported"/> when the page has no permission at all.
    /// </returns>
    public static PermissionResult? FromWebPermissionState(string? state) => state switch
    {
        "granted" => PermissionResult.Granted,
        "denied" => PermissionResult.PermanentlyDenied,
        "prompt" or "default" => null,
        _ => PermissionResult.NotSupported,
    };

    private static int Rank(PermissionResult result) => result switch
    {
        PermissionResult.Granted => 0,
        PermissionResult.Denied => 1,
        PermissionResult.PermanentlyDenied => 2,
        PermissionResult.NotSupported => 3,
        _ => throw new ArgumentOutOfRangeException(nameof(result), result, "Not a permission result."),
    };
}
