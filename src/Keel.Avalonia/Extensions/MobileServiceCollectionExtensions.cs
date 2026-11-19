using Keel.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Extensions;

/// <summary>
/// Registration of the capability set of a mobile head.
/// </summary>
/// <remarks>
/// The Avalonia package registers the desktop set, so a head has to replace it rather than add a second
/// registration: two answers to the same question would leave the one a view gets up to the container. The
/// replacement follows the policy of the heads — a set the application registered, before or after the call,
/// stays and answers.
/// </remarks>
public static class MobileServiceCollectionExtensions
{
    /// <summary>
    /// Makes <paramref name="capabilities"/> the set of the running application unless the application
    /// registered its own.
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

        services.ReplacePlatformDefault(ServiceDescriptor.Singleton(capabilities));

        return services;
    }
}
