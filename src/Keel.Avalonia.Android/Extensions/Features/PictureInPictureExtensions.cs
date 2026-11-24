using Keel.Abstractions.Services;
using Keel.Services.PictureInPicture;
using Microsoft.Extensions.DependencyInjection;


namespace Keel.Extensions.Features;

/// <summary>
/// Registers the Android picture-in-picture host instead of the desktop stub.
/// </summary>
public static class PictureInPictureExtensions
{
    /// <summary>
    /// Replaces the host with the Android one; call it from the activity once it exists.
    /// </summary>
    /// <remarks>
    /// The port is registered over any implementation of the application: the host is bound to the window of
    /// <paramref name="activity"/> and the screen of the call works with that window, not with a substitute.
    /// </remarks>
    /// <param name="services">The container.</param>
    /// <param name="activity">Activity whose window becomes the small one.</param>
    /// <returns>The same container, for chaining.</returns>
    public static IServiceCollection AddAndroidPictureInPicture(this IServiceCollection services, Activity activity)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(activity);

        services.ForcePlatformDefault(
          ServiceDescriptor.Singleton<IPictureInPictureHost>(new AndroidPictureInPictureHost(activity)));

        return services;
    }
}
