using Keel.Abstractions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Keel.Extensions;

/// <summary>
/// Registers the Android implementations of the mobile ports: picture-in-picture, system notifications, the
/// background session, the capability set of the head, the runtime permissions, the share sheet, the camera, the
/// state of the network and the private folders of the application.
/// </summary>
/// <remarks>
/// Call it from the activity, because the implementations need the running one. Everything the desktop package
/// registered keeps working: the calls only replace the stubs and the folder of the files.
/// </remarks>
public static class AndroidServiceCollectionExtensions
{
    /// <summary>
    /// Replaces the unsupported picture-in-picture host, the no-op notification service, the no-op background
    /// session, the no-op share and camera services, the desktop network state and the desktop permission service
    /// with the Android ones, and the desktop capability set with <see cref="AndroidCapabilities"/>.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="activity">Running activity of the application.</param>
    /// <returns>The same container, for chaining.</returns>
    public static IServiceCollection AddKeelAndroid(this IServiceCollection services, Activity activity)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(activity);

        services.AddAndroidPictureInPicture(activity);
        var notifications = new AndroidNotificationService(activity);
        services.Replace(ServiceDescriptor.Singleton<INotificationService>(notifications));
        services.Replace(ServiceDescriptor.Singleton<IBackgroundSession>(provider =>
          new AndroidBackgroundSession(
            activity,
            notifications,
            provider.GetRequiredService<IUiDispatcher>())));

        // The runtime permissions of the phone; the activity forwards the answer to HandleResult.
        services.Replace(ServiceDescriptor.Singleton<IPermissionService>(new AndroidPermissionService(activity)));
        services.Replace(ServiceDescriptor.Singleton<IConnectivityService>(provider =>
          new Keel.Android.ConnectivityService(
            activity,
            provider.GetRequiredService<IUiDispatcher>())));

        // The share sheet and the camera of the phone; the activity forwards the capture result to
        // AndroidPhotoService.HandleResult.
        var share = new AndroidShareService(activity);
        var photo = new AndroidPhotoService(activity);
        services.Replace(ServiceDescriptor.Singleton<IShareService>(share));
        services.Replace(ServiceDescriptor.Singleton<IPhotoService>(photo));

        // The set is a property of the head: a phone shows notifications, shares and takes photos, so the
        // desktop set has to go.
        services.AddKeelMobileCapabilities(new AndroidCapabilities(notifications, share, photo));

        // Files of the application live in the private folders of the package: FilesDir survives an update,
        // CacheDir may be cleared by the system, and both are readable only by this application.
        var files = new Java.IO.File(activity.FilesDir!, "Keel").AbsolutePath!;
        var cache = new Java.IO.File(activity.CacheDir!, "Keel").AbsolutePath!;

        services.Replace(ServiceDescriptor.Singleton<IAppStorage>(new FileAppStorage(
          files,
          cache,
          new Java.IO.File(cache, "Temporary").AbsolutePath!)));

        // Secrets are encrypted with a key of the Android Keystore and the payload lives in the private files.
        services.Replace(ServiceDescriptor.Singleton<ISecureStore>(provider =>
          new ProtectedSecretStore(
            provider.GetRequiredService<IAppStorage>(),
            new AndroidSecretProtector())));

        return services;
    }
}
