
namespace Keel.Abstractions.Services;

/// <summary>
/// Asks the user for the runtime permission a capability needs, separately from
/// <see cref="Keel.Abstractions.Services.ICapabilityService"/>, which only says what the build can do.
/// </summary>
/// <remarks>
/// <para>
/// The two questions are different and both are needed: a head declares a feature once, and the user allows it
/// at the moment the application first uses it. Asking belongs to a type of its own because it is an
/// interaction — it shows the dialog of the system, it may be refused for good and it answers with
/// <see cref="Keel.Models.Permissions.PermissionResult"/>, not with a boolean.
/// </para>
/// <para>
/// The question is about the device, not about a Keel control: a screen asks for
/// <see cref="Keel.Models.Platform.Capability.Microphone"/> even when the head declares no framework action behind it. A platform
/// without a request for the capability answers <see cref="Keel.Models.Permissions.PermissionResult.NotSupported"/>, and the
/// application then either calls the platform API directly — the browser asks while <c>getUserMedia</c> runs —
/// or keeps working without the feature.
/// </para>
/// <para>
/// The core alone registers <c>NoopPermissionService</c>, which answers <see cref="Keel.Models.Permissions.PermissionResult.NotSupported"/>
/// for everything except <see cref="Keel.Models.Platform.Capability.None"/>: a platform with no request has nothing to grant. The
/// desktop package replaces it with an implementation that has nothing to ask either and answers
/// <see cref="Keel.Models.Permissions.PermissionResult.Granted"/>, and every mobile and web package replaces it with the real request.
/// </para>
/// <para>
/// <see cref="Keel.Abstractions.Services.INotificationService.RequestPermissionAsync"/> stays the shortcut of the notification port: it
/// answers the same question in one boolean and keeps working. This service is the one to prefer when the
/// difference between a denial and a permanent one matters.
/// </para>
/// </remarks>
public interface IPermissionService
{
    /// <summary>
    /// Asks for every flag of <paramref name="capability"/> and reports the worst answer: a refusal of one of
    /// them is a refusal of the request as a whole.
    /// </summary>
    /// <param name="capability">Capability the application is about to use; <see cref="Keel.Models.Platform.Capability.None"/> is granted.</param>
    /// <param name="cancellationToken">Stops waiting for the dialog; the answer of the user is then lost.</param>
    /// <returns>What the platform and the user allowed.</returns>
    Task<PermissionResult> RequestAsync(Capability capability, CancellationToken cancellationToken = default);
}
