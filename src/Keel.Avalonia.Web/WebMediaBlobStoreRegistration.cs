using Keel.Abstractions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Keel.Extensions;

/// <summary>
/// The media cache of the web head: a page has no folder for the bytes, so the port answers through
/// <see cref="NoopMediaBlobStore"/>.
/// </summary>
/// <remarks>
/// The class is separate from <c>WebServiceCollectionExtensions</c> because the head is built for the
/// browser target only and a test on a plain .NET host cannot reference it; the test compiles this file instead
/// and drives the same registration code.
/// </remarks>
internal static class WebMediaBlobStoreRegistration
{
    /// <summary>
    /// Replaces the registration Keel made for <see cref="IMediaBlobStore"/> with
    /// <see cref="NoopMediaBlobStore"/> and leaves a registration of the application as it is.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="keelImplementations">
    /// Implementations Keel itself registers for the port: the no-op of the core and the file store of the
    /// desktop package. A descriptor with any other implementation belongs to the application and stays.
    /// </param>
    internal static void ReplaceKeelStore(IServiceCollection services, params Type[] keelImplementations)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(keelImplementations);

        for (var index = 0; index < services.Count; index++)
        {
            ServiceDescriptor descriptor = services[index];

            if (descriptor.ServiceType != typeof(IMediaBlobStore)
                || Array.IndexOf(keelImplementations, descriptor.ImplementationType) < 0)
            {
                continue;
            }

            services[index] = ServiceDescriptor.Singleton<IMediaBlobStore, NoopMediaBlobStore>();

            return;
        }

        // Either the application registered its own cache, which is the answer now, or nothing is registered at
        // all and the stub goes in so that the port is always present.
        services.TryAddSingleton<IMediaBlobStore, NoopMediaBlobStore>();
    }
}
