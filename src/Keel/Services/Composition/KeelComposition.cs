using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services.Composition;

/// <summary>
/// The registrations and tables an application collects before the provider is built. A single registration
/// keeps exactly the old path: its table is the one the container answers. Two or more sources are merged
/// behind a composite that asks the sources in reverse registration order — the same last-wins rule the
/// container has always used.
/// </summary>
internal sealed class KeelComposition
{
    private readonly List<IKeelRegistration> _registrations = [];
    private readonly List<Type> _types = [];
    private readonly HashSet<Type> _modules = [];
    private readonly List<ServiceDescriptor> _viewTables = [];
    private readonly List<ServiceDescriptor> _keyedViewTables = [];
    private readonly List<ServiceDescriptor> _routeTables = [];
    private readonly List<ServiceDescriptor> _dialogTables = [];
    private ServiceDescriptor? _viewComposite;
    private ServiceDescriptor? _keyedViewComposite;
    private ServiceDescriptor? _routeComposite;
    private ServiceDescriptor? _dialogComposite;

    /// <summary>
    /// Every view model and fragment the application and its modules registered, in the order the data
    /// templates used before: by full name, without duplicates.
    /// </summary>
    public IReadOnlyList<Type> RenderableTypes => _types
      .Where(IsRenderable)
      .Distinct()
      .OrderBy(type => type.FullName, StringComparer.Ordinal)
      .ToArray();

    public void AddRegistration(IKeelRegistration registration)
    {
        ArgumentNullException.ThrowIfNull(registration);

        if (!_registrations.Contains(registration))
        {
            _registrations.Add(registration);
        }
    }

    public void AddTypes(IEnumerable<Type> types)
    {
        ArgumentNullException.ThrowIfNull(types);

        foreach (var type in types)
        {
            if (!_types.Contains(type))
            {
                _types.Add(type);
            }
        }
    }

    /// <summary>Marks a module as configured; the second call for the same module does nothing.</summary>
    /// <param name="moduleType">Concrete module type.</param>
    /// <returns><c>true</c> when this call configured the module.</returns>
    public bool AddModule(Type moduleType)
    {
        ArgumentNullException.ThrowIfNull(moduleType);

        return _modules.Add(moduleType);
    }

    /// <summary>
    /// Moves the tables currently in the container into the composition and leaves the container with the
    /// single table it had before, or with a composite when there is more than one source. The empty tables
    /// registered by <c>RegisterFrameworkServices</c> are not sources.
    /// </summary>
    public void CaptureTables(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        Capture<IViewTable>(services, _viewTables, ref _viewComposite, static descriptor => descriptor.ImplementationInstance is NoViews);
        Capture<IKeyedViewTable>(services, _keyedViewTables, ref _keyedViewComposite, static _ => false);
        Capture<IRouteTable>(services, _routeTables, ref _routeComposite, static descriptor => descriptor.ImplementationInstance is NoRoutes);
        Capture<IDialogTable>(services, _dialogTables, ref _dialogComposite, static descriptor => descriptor.ImplementationInstance is NoDialogs);
    }

    /// <summary>
    /// Returns the composition of <paramref name="services"/>, creating and registering it on the first call.
    /// </summary>
    public static KeelComposition GetOrAdd(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        foreach (var descriptor in services)
        {
            if (descriptor.ServiceType == typeof(KeelComposition)
              && descriptor.ImplementationInstance is KeelComposition existing)
            {
                return existing;
            }
        }

        var composition = new KeelComposition();
        services.AddSingleton(composition);

        return composition;
    }

    private static void Capture<TService>(
      IServiceCollection services,
      List<ServiceDescriptor> sources,
      ref ServiceDescriptor? composite,
      Func<ServiceDescriptor, bool> isFallback)
      where TService : class
    {
        // The composite of the previous AddKeel call is ours; it is rebuilt after the new sources are read.
        if (composite is not null)
        {
            services.Remove(composite);
            composite = null;
        }

        foreach (var descriptor in services.Where(descriptor => descriptor.ServiceType == typeof(TService)).ToArray())
        {
            if (isFallback(descriptor))
            {
                continue;
            }

            services.Remove(descriptor);

            if (!sources.Any(existing => SameSource(existing, descriptor)))
            {
                sources.Add(descriptor);
            }
        }

        if (sources.Count == 0)
        {
            return;
        }

        if (typeof(TService) == typeof(IViewTable) || typeof(TService) == typeof(IKeyedViewTable))
        {
            sources.Sort((left, right) => ViewSourcePriority(left).CompareTo(ViewSourcePriority(right)));
        }

        if (sources.Count == 1)
        {
            // Keep the descriptor itself: an instance, a factory or a type registered by the application.
            services.Add(sources[0]);

            return;
        }

        var snapshot = sources.ToArray();
        composite = ServiceDescriptor.Singleton(
          typeof(TService),
          provider => CreateComposite<TService>(provider, snapshot));
        services.Add(composite);
    }

    private static int ViewSourcePriority(ServiceDescriptor descriptor)
    {
        if (descriptor.ImplementationInstance is NamedViewTable)
        {
            return 2;
        }

        return descriptor.ImplementationFactory is not null ? 1 : 0;
    }

    private static bool SameSource(ServiceDescriptor left, ServiceDescriptor right)
    {
        return ReferenceEquals(left.ImplementationInstance, right.ImplementationInstance)
          && left.ImplementationType == right.ImplementationType
          && Equals(left.ImplementationFactory, right.ImplementationFactory);
    }

    private static object CreateComposite<TService>(IServiceProvider provider, ServiceDescriptor[] sources)
      where TService : class
    {
        if (typeof(TService) == typeof(IViewTable))
        {
            return new CompositeViewTable(provider, sources);
        }

        if (typeof(TService) == typeof(IKeyedViewTable))
        {
            return new CompositeKeyedViewTable(provider, sources);
        }

        if (typeof(TService) == typeof(IRouteTable))
        {
            return new CompositeRouteTable(provider, sources);
        }

        return new CompositeDialogTable(provider, sources);
    }

    private static bool IsRenderable(Type type)
    {
        return typeof(Abstractions.Models.IViewModel).IsAssignableFrom(type)
          || typeof(Abstractions.Models.IFragment).IsAssignableFrom(type);
    }
}
