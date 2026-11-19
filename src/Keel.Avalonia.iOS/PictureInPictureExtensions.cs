using AVFoundation;
using Keel.Abstractions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Keel.Extensions;

/// <summary>
/// Registers the iOS picture-in-picture host instead of the desktop stub.
/// </summary>
public static class PictureInPictureExtensions
{
    /// <summary>
    /// Replaces the host with the iOS one.
    /// </summary>
    /// <remarks>
    /// The port is registered over any implementation of the application: the host is bound to the player layer
    /// of the call, and a substitute has no layer to show.
    /// </remarks>
    /// <param name="services">The container.</param>
    /// <param name="layer">Returns the player layer of the call, or <c>null</c> when there is no video.</param>
    /// <returns>The same container, for chaining.</returns>
    public static IServiceCollection AddIosPictureInPicture(
      this IServiceCollection services,
      Func<AVPlayerLayer?> layer)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(layer);

        services.ForcePlatformDefault(
          ServiceDescriptor.Singleton<IPictureInPictureHost>(new IosPictureInPictureHost(layer)));

        return services;
    }
}
