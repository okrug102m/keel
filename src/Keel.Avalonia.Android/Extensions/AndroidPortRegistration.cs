using Keel.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Extensions;

/// <summary>
/// The ports of the Android head.
/// </summary>
/// <remarks>
/// The class has no Android type in it: the head passes the implementations as instances and factories, so the
/// same file is compiled into the test project and the order of registrations is checked on a plain .NET host.
/// </remarks>
/// <param name="PictureInPicture">Host over the window of the activity.</param>
/// <param name="Notifications">Notifications of the system.</param>
/// <param name="Background">Foreground service that keeps the work alive.</param>
/// <param name="Permissions">Runtime permissions of the activity.</param>
/// <param name="Connectivity">Network state of the phone.</param>
/// <param name="Share">Share sheet of the system.</param>
/// <param name="Photo">Camera of the system.</param>
/// <param name="Capabilities">Set of capabilities the phone declares.</param>
/// <param name="AppStorage">Private folders of the package.</param>
/// <param name="SecureStore">Secrets under a key of the Android Keystore.</param>
internal sealed record AndroidPorts(
  IPictureInPictureHost PictureInPicture,
  INotificationService Notifications,
  Func<IServiceProvider, IBackgroundSession> Background,
  IPermissionService Permissions,
  Func<IServiceProvider, IConnectivityService> Connectivity,
  IShareService Share,
  IPhotoService Photo,
  ICapabilityService Capabilities,
  IAppStorage AppStorage,
  Func<IServiceProvider, ISecureStore> SecureStore);

/// <summary>
/// Registration of the Android ports.
/// </summary>
/// <remarks>
/// Picture-in-picture, notifications and the foreground session are the one exception to the policy of the
/// heads: each of them is bound to the object of the activity and the capability set and the session are built
/// around the very same instances, so the head registers them over any registration of the application.
/// </remarks>
internal static class AndroidPortRegistration
{
    /// <summary>
    /// Puts the ports of the phone into the container.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="ports">Implementations of the head.</param>
    internal static void Register(IServiceCollection services, AndroidPorts ports)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(ports);

        // Bound to the activity and to the set the head builds around them: the head cannot work with a
        // substitute here.
        services.ForcePlatformDefault(ServiceDescriptor.Singleton(ports.PictureInPicture));
        services.ForcePlatformDefault(ServiceDescriptor.Singleton(ports.Notifications));
        services.ForcePlatformDefault(ServiceDescriptor.Singleton(ports.Background));

        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.Permissions));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.Connectivity));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.Share));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.Photo));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.Capabilities));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.AppStorage));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.SecureStore));
    }
}
