using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Extensions.Views;

/// <summary>
/// Explicit view pairs and the <c>XViewModel</c> -> <c>XView</c> convention. A pair registered here is
/// asked before <c>[View]</c> and before the convention.
/// </summary>
public static class ViewBindingServiceCollectionExtensions
{
    /// <summary>Pairs a view model with the view named by the convention.</summary>
    /// <typeparam name="TViewModel">View model of the pair.</typeparam>
    /// <param name="services">The container.</param>
    /// <returns>The same container.</returns>
    public static IServiceCollection BindByName<TViewModel>(this IServiceCollection services)
      where TViewModel : class, IViewModel
    {
        ArgumentNullException.ThrowIfNull(services);

        var composition = KeelComposition.GetOrAdd(services);
        composition.AddTypes([typeof(TViewModel)]);
        services.AddSingleton<IViewTable>(provider => new ConventionViewTable(
          provider.GetRequiredService<INameViewResolver>(),
          typeof(TViewModel)));
        composition.CaptureTables(services);

        return services;
    }

    /// <summary>Pairs a view model with an explicit view.</summary>
    /// <typeparam name="TViewModel">View model of the pair.</typeparam>
    /// <typeparam name="TView">View of the pair.</typeparam>
    /// <param name="services">The container.</param>
    /// <returns>The same container.</returns>
    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2087",
      Justification = "Both types are written as typeof(T) in the application, so their constructors are rooted.")]
    public static IServiceCollection BindByName<TViewModel, TView>(this IServiceCollection services)
      where TViewModel : class, IViewModel
    {
        ArgumentNullException.ThrowIfNull(services);

        Add(services, typeof(TViewModel), typeof(TView));

        return services;
    }

    /// <summary>Finds the pair of a view model by the name in the generated name table.</summary>
    /// <param name="services">The container.</param>
    /// <param name="name">Full or unique short name of the view model.</param>
    /// <returns>The same container.</returns>
    public static IServiceCollection BindByName(this IServiceCollection services, string name)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var composition = KeelComposition.GetOrAdd(services);
        services.AddSingleton<IViewTable>(provider => new NameLookupViewTable(
          provider.GetRequiredService<INameViewResolver>(),
          name));
        composition.CaptureTables(services);

        return services;
    }

    /// <summary>Pairs a view model with a view under a key.</summary>
    /// <param name="services">The container.</param>
    /// <param name="key">Key of the pair; only a key, not a route or a module name.</param>
    /// <param name="viewModelType">View model of the pair.</param>
    /// <param name="viewType">View of the pair.</param>
    /// <returns>The same container.</returns>
    public static IServiceCollection Bind(
      this IServiceCollection services,
      string key,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type viewModelType,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type viewType)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(viewModelType);
        ArgumentNullException.ThrowIfNull(viewType);

        var table = NamedTable(services);
        table.Add(key, viewModelType, viewType);
        var composition = KeelComposition.GetOrAdd(services);
        composition.AddTypes([viewModelType]);
        composition.CaptureTables(services);

        return services;
    }

    private static void Add(
      IServiceCollection services,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type viewModelType,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type viewType)
    {
        var table = NamedTable(services);
        table.Add(viewModelType, viewType);
        KeelComposition.GetOrAdd(services).AddTypes([viewModelType]);
        KeelComposition.GetOrAdd(services).CaptureTables(services);
    }

    private static NamedViewTable NamedTable(IServiceCollection services)
    {
        foreach (var descriptor in services)
        {
            if (descriptor.ServiceType == typeof(IViewTable)
              && descriptor.ImplementationInstance is NamedViewTable instance)
            {
                return instance;
            }
        }

        var table = new NamedViewTable();
        services.AddSingleton<IViewTable>(table);
        services.AddSingleton<IKeyedViewTable>(table);

        return table;
    }

    private sealed class NameLookupViewTable : IViewTable
    {
        private readonly INameViewResolver _names;
        private readonly string _name;

        public NameLookupViewTable(INameViewResolver names, string name)
        {
            _names = names;
            _name = name;

            if (!names.TryResolve(name, out _, out _))
            {
                throw new InvalidOperationException(
                  $"Unknown view-model pair '{name}'. Known names: {string.Join(", ", names.Names)}.");
            }
        }

        public bool TryResolve(
          Type viewModelType,
          [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType)
        {
            if (_names.TryResolve(_name, out var resolvedModel, out viewType)
              && resolvedModel == viewModelType)
            {
                return true;
            }

            viewType = null!;

            return false;
        }
    }
}
