using Keel.Abstractions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Keel.Extensions;

/// <summary>
/// Registers the Android picture-in-picture host instead of the desktop stub.
/// </summary>
public static class PictureInPictureExtensions
{
    /// <summary>
    /// Replaces the unsupported host with the Android one; call it from the activity once it exists.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="activity">Activity whose window becomes the small one.</param>
    /// <returns>The same container, for chaining.</returns>
    public static IServiceCollection AddAndroidPictureInPicture(this IServiceCollection services, Activity activity)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(activity);

        services.Replace(ServiceDescriptor.Singleton<IPictureInPictureHost>(new AndroidPictureInPictureHost(activity)));

        return services;
    }
}
