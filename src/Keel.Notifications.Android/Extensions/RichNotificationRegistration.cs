using Keel.Notifications;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Extensions;

/// <summary>
/// Registration of the rich notification port.
/// </summary>
/// <remarks>
/// The port belongs to the package, not to the core, so nothing answers it until the application asks for it;
/// once registered, a registration of the application wins, whether it was made before or after the call —
/// the policy of <see cref="KeelDefaults"/> every Keel head follows.
/// </remarks>
internal static class RichNotificationRegistration
{
    internal static void Register(
      IServiceCollection services,
      Func<IServiceProvider, IRichNotificationService> factory)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(factory);

        services.TryAddKeelDefault(ServiceDescriptor.Singleton(factory));
    }
}
