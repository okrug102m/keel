using Keel.Abstractions.Modules;
using Keel.Services.Modules;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Extensions.Modules;

/// <summary>
/// Adds a module to the application. The module is a class with a parameterless constructor; its
/// <c>Configure</c> method registers screens, fragments and services through <see cref="IKeelModuleBuilder"/>.
/// </summary>
public static class ModuleServiceCollectionExtensions
{
    /// <summary>Registers the module and its screens; a second call for the same module does nothing.</summary>
    /// <typeparam name="TModule">Concrete module type.</typeparam>
    /// <param name="services">Container of the application.</param>
    /// <returns>The same container, for chaining.</returns>
    public static IServiceCollection AddKeelModule<TModule>(this IServiceCollection services)
      where TModule : IKeelModule, new()
    {
        ArgumentNullException.ThrowIfNull(services);

        var composition = KeelComposition.GetOrAdd(services);

        if (!composition.AddModule(typeof(TModule)))
        {
            return services;
        }

        // The module may be added before or after AddKeel; the framework has to be present either way.
        services.AddKeel();

        var routes = GetOrAddRoutes(services);
        var builder = new ModuleBuilder(services, composition, routes);
        new TModule().Configure(builder);

        // A module may add a table after AddKeel has captured the ones it saw.
        composition.CaptureTables(services);

        return services;
    }

    private static ModuleRouteTable GetOrAddRoutes(IServiceCollection services)
    {
        foreach (var descriptor in services)
        {
            if (descriptor.ImplementationInstance is ModuleRouteTable existing)
            {
                return existing;
            }
        }

        var routes = new ModuleRouteTable();
        services.AddSingleton(routes);
        services.AddSingleton<IRouteTable>(provider => routes.Bind(provider));

        return routes;
    }
}
