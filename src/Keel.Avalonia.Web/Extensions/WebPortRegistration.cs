using Keel.Abstractions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Extensions;

/// <summary>
/// The ports of a page, as the web head hands them to the policy: every one of them is replaceable, because a
/// page is not bound to an object of the platform the way the notifications or the picture-in-picture of an
/// activity are.
/// </summary>
/// <remarks>
/// The class has no browser type in it: the head passes the implementations as factories, so the same file is
/// compiled into the test project and the order of registrations is checked on a plain .NET host.
/// </remarks>
/// <param name="DialogHost">Dialog as an overlay of the page.</param>
/// <param name="Notifications">Notifications of the browser.</param>
/// <param name="WindowPlacement">Sizes and positions in <c>localStorage</c>.</param>
/// <param name="Share">Share sheet of the browser.</param>
/// <param name="Photo">Camera input of the page.</param>
/// <param name="Capabilities">Set of capabilities the page declares.</param>
/// <param name="Permissions">Permissions of the page.</param>
/// <param name="Connectivity">Network state of the page.</param>
/// <param name="WebStorage">Storage of the page.</param>
/// <param name="AppStorage">Files of the application in <c>localStorage</c>.</param>
/// <param name="SettingsStore">Settings of the application in <c>localStorage</c>.</param>
/// <param name="SecureStore">Secrets protected with WebCrypto.</param>
/// <param name="BackRouter">Chain of the back button of the tab.</param>
internal sealed record WebPorts(
  Func<IServiceProvider, IDialogHost> DialogHost,
  Func<IServiceProvider, INotificationService> Notifications,
  Func<IServiceProvider, IWindowPlacementStore> WindowPlacement,
  Func<IServiceProvider, IShareService> Share,
  Func<IServiceProvider, IPhotoService> Photo,
  Func<IServiceProvider, ICapabilityService> Capabilities,
  Func<IServiceProvider, IPermissionService> Permissions,
  Func<IServiceProvider, IConnectivityService> Connectivity,
  Func<IServiceProvider, IWebStorage> WebStorage,
  Func<IServiceProvider, IAppStorage> AppStorage,
  Func<IServiceProvider, ISettingsStore> SettingsStore,
  Func<IServiceProvider, ISecureStore> SecureStore,
  Func<IServiceProvider, IBackRouter> BackRouter);

/// <summary>
/// Registration of the web ports: each one replaces the default of Keel and leaves a registration of the
/// application in place.
/// </summary>
internal static class WebPortRegistration
{
    /// <summary>
    /// Puts the ports of the page into the container.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="ports">Implementations of the head.</param>
    internal static void Register(IServiceCollection services, WebPorts ports)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(ports);

        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.DialogHost));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.Notifications));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.WindowPlacement));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.Share));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.Photo));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.Capabilities));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.Permissions));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.Connectivity));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.WebStorage));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton<IMediaBlobStore>(_ => new NoopMediaBlobStore()));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.AppStorage));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.SettingsStore));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.SecureStore));
        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(ports.BackRouter));
    }
}
