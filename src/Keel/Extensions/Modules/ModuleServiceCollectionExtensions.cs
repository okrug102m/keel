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

        return Configure<TModule>(services, composition);
    }

    /// <summary>
    /// Registers the module and the generated registration of its assembly. The generated entry point uses this
    /// overload, so a module does not need the reflective assembly scan of <c>AddKeel()</c>.
    /// </summary>
    /// <typeparam name="TModule">Concrete module type.</typeparam>
    /// <param name="services">Container of the application.</param>
    /// <param name="registration">Generated registration of the module assembly.</param>
    /// <returns>The same container, for chaining.</returns>
    public static IServiceCollection AddKeelModule<TModule>(
      this IServiceCollection services,
      IKeelRegistration registration)
      where TModule : IKeelModule, new()
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(registration);

        var composition = KeelComposition.GetOrAdd(services);

        // The tables of the module assembly must be present even when Configure already ran through the
        // parameterless overload; AddRegistration and CaptureTables deduplicate their sources.
        services.AddKeel(registration);

        return composition.AddModule(typeof(TModule))
          ? Configure<TModule>(services, composition)
          : services;
    }

    private static IServiceCollection Configure<TModule>(IServiceCollection services, KeelComposition composition)
      where TModule : IKeelModule, new()
    {
        var routes = GetOrAddRoutes(services);
        var filters = GetOrAddFilters(services);
        var builder = new ModuleBuilder(services, composition, routes, filters);
        new TModule().Configure(builder);

        // A module may add a table after AddKeel has captured the ones it saw.
        composition.CaptureTables(services);

        return services;
    }

    private static ScreenFilterRegistry GetOrAddFilters(IServiceCollection services)
    {
        foreach (var descriptor in services)
        {
            if (descriptor.ImplementationInstance is ScreenFilterRegistry existing)
            {
                return existing;
            }
        }

        var filters = new ScreenFilterRegistry();
        services.AddSingleton(filters);
        return filters;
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
