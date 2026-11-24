using Keel.Services.Notifications;
using Keel.Services.Permissions;
using Keel.Services.Secrets;
using Microsoft.Extensions.DependencyInjection;


namespace Keel.Extensions.DependencyInjection;

/// <summary>
/// Registers the iOS implementations of the mobile ports.
/// </summary>
/// <remarks>
/// <para>
/// Call it while the application starts: the notification service installs the delegate that receives taps, and
/// a tap that launched the application reaches it only if it is already there.
/// </para>
/// <para>
/// <see cref="INotificationService"/> is the exception to the policy of the heads and is replaced even when the
/// application registered its own implementation: the service installs the delegate of the notification center,
/// and the permission service is built over that same instance. The other ports are replaced only when they are
/// still the defaults of Keel.
/// </para>
/// </remarks>
public static class IosServiceCollectionExtensions
{
    /// <summary>
    /// Puts the iOS notification service, the permission service over it and the Keychain secret store into the
    /// container.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <returns>The same container, for chaining.</returns>
    public static IServiceCollection AddKeelIos(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var notifications = new IosNotificationService();

        IosPortRegistration.Register(services, new IosPorts(
          Notifications: notifications,
          // The permission request of the head is sent through the same notification service.
          Permissions: new IosPermissionService(notifications),
          // A secret is a generic password of the Keychain: the system keeps it, the application stores nothing.
          SecureStore: new IosKeychainSecretStore()));

        return services;
    }

    /// <summary>
    /// Same as <see cref="AddKeelIos(IServiceCollection)"/> and replaces the picture-in-picture stub with the
    /// host over the player layer of the call.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="layer">Returns the player layer of the call, or <c>null</c> when there is no video.</param>
    /// <returns>The same container, for chaining.</returns>
    public static IServiceCollection AddKeelIos(
      this IServiceCollection services,
      Func<AVFoundation.AVPlayerLayer?> layer)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services.AddKeelIos().AddIosPictureInPicture(layer);
    }
}
