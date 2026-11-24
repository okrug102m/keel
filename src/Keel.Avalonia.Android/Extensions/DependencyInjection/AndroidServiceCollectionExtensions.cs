using Keel.Abstractions.Services;
using Keel.Abstractions.Stores;
using Keel.Services.Background;
using Keel.Services.Capabilities;
using Keel.Services.Connectivity;
using Keel.Services.Notifications;
using Keel.Services.Permissions;
using Keel.Services.Photos;
using Keel.Services.PictureInPicture;
using Keel.Services.Secrets;
using Keel.Services.Sharing;
using Keel.Services.Storage;
using Keel.Stores.Secrets;
using Microsoft.Extensions.DependencyInjection;


namespace Keel.Extensions.DependencyInjection;

/// <summary>
/// Registers the Android implementations of the mobile ports: picture-in-picture, system notifications, the
/// background session, the capability set of the head, the runtime permissions, the share sheet, the camera, the
/// state of the network and the private folders of the application.
/// </summary>
/// <remarks>
/// <para>
/// Call it from the activity, because the implementations need the running one. Everything the desktop package
/// registered keeps working: the head replaces the defaults of Keel and leaves a registration of the application
/// alone, whether the application made it before or after this call.
/// </para>
/// <para>
/// Three ports are the exception and are replaced even when the application registered its own implementation:
/// <see cref="IPictureInPictureHost"/>, <see cref="INotificationService"/> and <see cref="IBackgroundSession"/>.
/// They are bound to the activity and the notification service of this call — the foreground session and the
/// capability set of the head are built around those very instances — so a substitute would leave the head
/// inconsistent. Every other port follows the policy of the heads.
/// </para>
/// </remarks>
public static class AndroidServiceCollectionExtensions
{
    /// <summary>
    /// Puts the Android ports into the container: the picture-in-picture host, the notifications, the foreground
    /// session, the runtime permissions, the network state, the share sheet, the camera, the capability set and
    /// the private folders of the package.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="activity">Running activity of the application.</param>
    /// <returns>The same container, for chaining.</returns>
    public static IServiceCollection AddKeelAndroid(this IServiceCollection services, Activity activity)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(activity);

        var notifications = new AndroidNotificationService(activity);
        var share = new AndroidShareService(activity);
        var photo = new AndroidPhotoService(activity);

        // Files of the application live in the private folders of the package: FilesDir survives an update,
        // CacheDir may be cleared by the system, and both are readable only by this application.
        var files = new Java.IO.File(activity.FilesDir!, "Keel").AbsolutePath!;
        var cache = new Java.IO.File(activity.CacheDir!, "Keel").AbsolutePath!;

        AndroidPortRegistration.Register(services, new AndroidPorts(
          PictureInPicture: new AndroidPictureInPictureHost(activity),
          Notifications: notifications,
          // The session owns the foreground service of the activity and the notification of the head.
          Background: provider => new AndroidBackgroundSession(
            activity,
            notifications,
            provider.GetRequiredService<IUiDispatcher>()),
          // The runtime permissions of the phone; the activity forwards the answer to HandleResult.
          Permissions: new AndroidPermissionService(activity),
          Connectivity: provider => new Keel.Services.Connectivity.AndroidConnectivityService(
            activity,
            provider.GetRequiredService<IUiDispatcher>()),
          // The share sheet and the camera of the phone; the activity forwards the capture result to
          // AndroidPhotoService.HandleResult.
          Share: share,
          Photo: photo,
          // The set is a property of the head: a phone shows notifications, shares and takes photos.
          Capabilities: new AndroidCapabilities(notifications, share, photo),
          AppStorage: new FileAppStorage(
            files,
            cache,
            new Java.IO.File(cache, "Temporary").AbsolutePath!),
          // Secrets are encrypted with a key of the Android Keystore and the payload lives in the private files.
          SecureStore: provider => new ProtectedSecretStore(
            provider.GetRequiredService<IAppStorage>(),
            new AndroidSecretProtector())));

        return services;
    }
}
