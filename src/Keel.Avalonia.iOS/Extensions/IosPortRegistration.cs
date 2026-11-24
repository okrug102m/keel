using Keel.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Extensions;

/// <summary>
/// The ports of the iOS head.
/// </summary>
/// <remarks>
/// The class has no iOS type in it: the head passes the implementations as instances, so the same file is
/// compiled into the test project and the order of registrations is checked on a plain .NET host.
/// </remarks>
/// <param name="Notifications">Notifications of the system.</param>
/// <param name="Permissions">Authorization of the notification center and of the camera.</param>
/// <param name="SecureStore">Secrets in the Keychain.</param>
internal sealed record IosPorts(
  INotificationService Notifications,
  IPermissionService Permissions,
  ISecureStore SecureStore);

/// <summary>
/// Registration of the iOS ports.
/// </summary>
/// <remarks>
/// Notifications are the one exception to the policy of the heads: the service installs the delegate that
/// receives the taps, and the permission service of the head is built over the very same instance, so a
/// substitute would leave the permission request pointing at a delegate nobody installed.
/// </remarks>
internal static class IosPortRegistration
{
    /// <summary>
    /// Puts the ports of the phone into the container.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="ports">Implementations of the head.</param>
    internal static void Register(IServiceCollection services, IosPorts ports)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(ports);

        services.ForcePlatformDefault(ServiceDescriptor.Singleton(ports.Notifications));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.Permissions));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.SecureStore));
    }
}
