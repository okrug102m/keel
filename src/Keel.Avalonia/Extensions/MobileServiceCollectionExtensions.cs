using Keel.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Keel.Extensions;

/// <summary>
/// Registration of the capability set of a mobile head.
/// </summary>
/// <remarks>
/// The Avalonia package registers the desktop set, so a head has to replace it rather than add a second
/// registration: two answers to the same question would leave the one a view gets up to the container.
/// </remarks>
public static class MobileServiceCollectionExtensions
{
    /// <summary>
    /// Makes <paramref name="capabilities"/> the one set of the running application.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="capabilities">What the head really does.</param>
    /// <returns>The same container, for chaining.</returns>
    public static IServiceCollection AddKeelMobileCapabilities(
      this IServiceCollection services,
      ICapabilityService capabilities)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(capabilities);

        services.Replace(ServiceDescriptor.Singleton(capabilities));

        return services;
    }
}
