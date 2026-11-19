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
        // A page has no separate windows: a dialog is an overlay in the root of the application.
        services.Replace(ServiceDescriptor.Singleton<IDialogHost, OverlayDialogHost>());

        // The notification port of the browser; the stub of the desktop package is replaced, not wrapped.
        services.Replace(ServiceDescriptor.Singleton<INotificationService, WebNotificationService>());

        // Sizes and positions live in localStorage instead of a file folder that a page does not have.
        services.Replace(ServiceDescriptor.Singleton<IWindowPlacementStore, WebWindowPlacementStore>());

        // The share sheet and the camera input of the page; IsSupported of each one is the honest answer of the
        // browser, and the set below only declares what they answer.
        services.Replace(ServiceDescriptor.Singleton<IShareService, WebShareService>());
        services.Replace(ServiceDescriptor.Singleton<IPhotoService, WebPhotoService>());

        // A link, the clipboard, a picked file, a notification, a share and a photo are what the page can do;
        // the set binds every flag to the port registered above.
        services.Replace(ServiceDescriptor.Singleton<ICapabilityService>(provider => new WebCapabilities(
          provider.GetRequiredService<INotificationService>(),
          provider.GetRequiredService<IShareService>(),
          provider.GetRequiredService<IPhotoService>())));

        // Notifications are asked through the Permissions API of the page; the camera and the microphone are
        // asked by the browser itself while getUserMedia runs, so this service reports them as not supported.
        services.Replace(ServiceDescriptor.Singleton<IPermissionService, WebPermissionService>());

        // The network of the page: navigator.onLine and its online/offline events, not the desktop interfaces.
        services.Replace(ServiceDescriptor.Singleton<IConnectivityService>(
          provider => new Keel.Web.ConnectivityService(provider.GetRequiredService<IUiDispatcher>())));

        services.TryAddSingleton<IWebStorage, WebStorage>();

        // A page has no file folder, so the byte cache of the desktop package gives way to the no-op: the port
        // stays in the container, IsSupported answers false and a write answers false. Only a registration Keel
        // made is replaced; a cache the application registered before AddKeelWeb is what answers.
        WebMediaBlobStoreRegistration.ReplaceKeelStore(
          services,
          typeof(NoopMediaBlobStore),
          typeof(FileMediaBlobStore));

        // A page has no folders: the same files and settings live in localStorage, one prefix per root.
        services.Replace(ServiceDescriptor.Singleton<IAppStorage, WebAppStorage>());
        services.Replace(ServiceDescriptor.Singleton<ISettingsStore>(
          provider => new WebSettingsStore(provider.GetRequiredService<IAppStorage>())));

        // A secret is encrypted with WebCrypto before it reaches localStorage; the non-extractable key lives in
        // IndexedDB, so a copy of the storage alone does not open a value.
        services.Replace(ServiceDescriptor.Singleton<ISecureStore>(provider =>
          new ProtectedSecretStore(
            provider.GetRequiredService<IAppStorage>(),
            new WebCryptoSecretProtector())));

        // The chain stays the same; the wrapper adds the back button of the tab to it.
        services.TryAddSingleton<BackRouter>();
        services.TryAddSingleton<WebBackRouter>();
        services.Replace(ServiceDescriptor.Singleton<IBackRouter>(provider =>
          provider.GetRequiredService<WebBackRouter>()));

        return types;
    }
}
