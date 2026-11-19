using Keel.Abstractions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Keel.Extensions;

/// <summary>
/// Registers the Android implementations of the mobile ports: picture-in-picture, system notifications and the
/// private folders of the application.
/// </summary>
/// <remarks>
/// Call it from the activity, because both implementations need the running activity. Everything the desktop
/// package registered keeps working: the calls only replace the stubs and the folder of the files.
/// </remarks>
public static class AndroidServiceCollectionExtensions
{
    /// <summary>
    /// Replaces the unsupported picture-in-picture host and the no-op notification service with the Android ones.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="activity">Running activity of the application.</param>
    /// <returns>The same container, for chaining.</returns>
    public static IServiceCollection AddKeelAndroid(this IServiceCollection services, Activity activity)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(activity);

        services.AddAndroidPictureInPicture(activity);
        services.Replace(ServiceDescriptor.Singleton<INotificationService>(new AndroidNotificationService(activity)));

        // Files of the application live in the private folders of the package: FilesDir survives an update,
        // CacheDir may be cleared by the system, and both are readable only by this application.
        var files = new Java.IO.File(activity.FilesDir!, "Keel").AbsolutePath!;
        var cache = new Java.IO.File(activity.CacheDir!, "Keel").AbsolutePath!;

        services.Replace(ServiceDescriptor.Singleton<IAppStorage>(new FileAppStorage(
          files,
          cache,
          new Java.IO.File(cache, "Temporary").AbsolutePath!)));

        return services;
    }
}
