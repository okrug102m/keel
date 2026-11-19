using System.Reflection;
using Keel.Abstractions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Keel.Extensions;

/// <summary>
/// Composition of the web layer: everything the Avalonia package registers plus the ports a page has — dialogs as
/// overlays, the capabilities of the browser, the permissions of the page, the network of the page, storage in
/// localStorage, the back button of the tab, Web Notifications, the share sheet and the camera input.
/// </summary>
public static class WebServiceCollectionExtensions
{
    /// <summary>
    /// Registers the framework, the Avalonia layer and the web ports.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="assemblies">Assemblies to scan; the default is the entry assembly and its Keel users.</param>
    /// <returns>The view model and fragment types found by the scan, used to build data templates.</returns>
    public static IReadOnlyList<Type> AddKeelWeb(this IServiceCollection services, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);

        return RegisterPorts(services, services.AddKeelAvalonia(assemblies));
    }

    /// <summary>
    /// Same as <see cref="AddKeelWeb(IServiceCollection, Assembly[])"/> and applies the runtime settings the
    /// application names once at startup.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="configure">Fills the values that are copied into <see cref="KeelRuntime"/>.</param>
    /// <param name="assemblies">Assemblies to scan; the default is the entry assembly and its Keel users.</param>
    /// <returns>The view model and fragment types found by the scan, used to build data templates.</returns>
    public static IReadOnlyList<Type> AddKeelWeb(
      this IServiceCollection services,
      Action<KeelOptions> configure,
      params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        return RegisterPorts(services, services.AddKeelAvalonia(configure, assemblies));
    }

    /// <summary>
    /// Same as <see cref="AddKeelWeb(IServiceCollection, Assembly[])"/> and takes the application types from the
    /// registration the generator wrote at compile time instead of scanning for them.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="registration">Tables the generator wrote for the assembly of the application.</param>
    /// <param name="assemblies">Additional assemblies to scan for plugins; empty by default.</param>
    /// <returns>The view model and fragment types the registration declares.</returns>
    public static IReadOnlyList<Type> AddKeelWeb(
      this IServiceCollection services,
      IKeelRegistration registration,
      params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(registration);

        return RegisterPorts(services, services.AddKeelAvalonia(registration, assemblies));
    }

    private static IReadOnlyList<Type> RegisterPorts(IServiceCollection services, IReadOnlyList<Type> types)
    {
        // The chain itself is not a port: the web router wraps it for the back button of the tab, and both live
        // next to it in the container.
        services.TryAddSingleton<BackRouter>();
        services.TryAddSingleton<WebBackRouter>();

        // Every port below replaces the default of Keel and leaves a registration of the application alone,
        // whether the application made it before or after this call.
        WebPortRegistration.Register(services, new WebPorts(
          // A page has no separate windows: a dialog is an overlay in the root of the application.
          DialogHost: provider => new OverlayDialogHost(provider.GetRequiredService<IOverlayService>()),
          // The tap of the page arrives through the dispatcher; the service subscribes on creation.
          Notifications: provider => new WebNotificationService(provider.GetRequiredService<IUiDispatcher>()),
          // Sizes and positions live in localStorage instead of a file folder that a page does not have.
          WindowPlacement: provider => new WebWindowPlacementStore(provider.GetRequiredService<IWebStorage>()),
          // The share sheet and the camera input of the page; IsSupported of each one is the honest answer of
          // the browser, and the set below only declares what they answer.
          Share: _ => new WebShareService(),
          Photo: _ => new WebPhotoService(),
          // A link, the clipboard, a picked file, a notification, a share and a photo are what the page can do;
          // the set binds every flag to the port registered here.
          Capabilities: provider => new WebCapabilities(
            provider.GetRequiredService<INotificationService>(),
            provider.GetRequiredService<IShareService>(),
            provider.GetRequiredService<IPhotoService>()),
          // Notifications are asked through the Permissions API of the page; the camera and the microphone are
          // asked by the browser itself while getUserMedia runs, so this service reports them as not supported.
          Permissions: _ => new WebPermissionService(),
          // The network of the page: navigator.onLine and its online/offline events, not the desktop interfaces.
          Connectivity: provider => new Keel.Web.ConnectivityService(
            provider.GetRequiredService<IUiDispatcher>()),
          // The storage of the page: localStorage through the bridge.
          WebStorage: _ => new WebStorage(),
          // A page has no folders: the same files and settings live in localStorage, one prefix per root.
          AppStorage: provider => new WebAppStorage(provider.GetRequiredService<IWebStorage>()),
          SettingsStore: provider => new WebSettingsStore(provider.GetRequiredService<IAppStorage>()),
          // A secret is encrypted with WebCrypto before it reaches localStorage; the non-extractable key lives
          // in IndexedDB, so a copy of the storage alone does not open a value.
          SecureStore: provider => new ProtectedSecretStore(
            provider.GetRequiredService<IAppStorage>(),
            new WebCryptoSecretProtector()),
          // The chain stays the same; the wrapper adds the back button of the tab to it.
          BackRouter: provider => provider.GetRequiredService<WebBackRouter>()));

        return types;
    }
}
