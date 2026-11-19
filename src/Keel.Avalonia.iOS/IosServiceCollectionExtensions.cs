using Keel.Abstractions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Keel.Extensions;

/// <summary>
/// Registers the iOS implementations of the mobile ports.
/// </summary>
/// <remarks>
/// Call it while the application starts: the notification service installs the delegate that receives taps, and
/// a tap that launched the application reaches it only if it is already there.
/// </remarks>
public static class IosServiceCollectionExtensions
{
    /// <summary>
    /// Replaces the no-op notification service with the iOS one.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <returns>The same container, for chaining.</returns>
    public static IServiceCollection AddKeelIos(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.Replace(ServiceDescriptor.Singleton<INotificationService>(new IosNotificationService()));

        // A secret is a generic password of the Keychain: the system keeps it, the application stores nothing.
        services.Replace(ServiceDescriptor.Singleton<ISecureStore>(new IosKeychainSecretStore()));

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
