using System.Reflection;
using Keel.Abstractions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Keel.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the framework services and every <see cref="IViewModel"/>, <see cref="IFragment"/> and
    /// <see cref="IWindowViewModel"/> found in the given assemblies (the entry assembly by default).
    /// </summary>
    /// <returns>The discovered view model and fragment types, used to build data templates.</returns>
    public static IReadOnlyList<Type> AddKeel(
      this IServiceCollection services,
      params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<INavigationService, NavigationService>();
        // Overridden by the platform packages: the core has no UI thread of its own.
        services.TryAddSingleton<IUiDispatcher, ImmediateUiDispatcher>();
        // One instance behind three interfaces: ownership is shared, so the type cache and the slots
        // must live in the same object.
        services.TryAddScoped<FragmentService>();
        services.TryAddScoped<IFragmentService>(provider => provider.GetRequiredService<FragmentService>());
        services.TryAddScoped<ITypedFragments>(provider => provider.GetRequiredService<FragmentService>());
        services.TryAddScoped<IFragmentSlots>(provider => provider.GetRequiredService<FragmentService>());
        services.TryAddScoped<IFragmentStore>(provider => provider.GetRequiredService<FragmentService>());
        services.TryAddScoped<IMessengerService, MessageService>();
        services.TryAddSingleton<WindowViewModelLifetime>();
        services.TryAddSingleton<IDialogService, DialogService>();
        // Replaced by the platform packages: the core cannot draw a window.
        services.TryAddSingleton<IDialogHost, UnsupportedDialogHost>();

        var types = CandidateAssemblies(assemblies)
          .SelectMany(GetTypes)
          .Where(IsInstantiable)
          .OrderBy(type => type.FullName, StringComparer.Ordinal)
          .ToArray();

        foreach (var type in types)
        {
            if (typeof(IWindowViewModel).IsAssignableFrom(type))
            {
                services.TryAddSingleton(type, provider => CreateWindowViewModel(provider, type));
            }
            else if (typeof(IViewModel).IsAssignableFrom(type))
            {
                services.TryAddScoped(type);
            }
            else if (typeof(IFragment).IsAssignableFrom(type))
            {
                // Through a factory: a fragment may take constructor arguments (CreateFragment with data),
                // and ValidateOnBuild must not fail on types the container cannot build by itself.
                services.TryAddTransient(type, provider => ActivatorUtilities.CreateInstance(provider, type));
            }
        }

        return types.Where(IsRenderable).ToArray();
    }

    private static object CreateWindowViewModel(IServiceProvider provider, Type type)
    {
        var viewModel = (IWindowViewModel)ActivatorUtilities.CreateInstance(provider, type);

        if (viewModel is IServiceProviderHost host)
        {
            host.AttachServices(provider);
        }

        provider.GetRequiredService<WindowViewModelLifetime>().Track(viewModel);
        viewModel.OnCreated();
        return viewModel;
    }

    private static bool IsInstantiable(Type type)
    {
        return !type.IsAbstract
          && !type.IsInterface
          && !type.IsGenericTypeDefinition
          && !type.IsValueType;
    }

    private static bool IsRenderable(Type type)
    {
        return typeof(IViewModel).IsAssignableFrom(type) || typeof(IFragment).IsAssignableFrom(type);
    }

    private static IEnumerable<Assembly> CandidateAssemblies(Assembly[] explicitAssemblies)
    {
        if (explicitAssemblies.Length > 0)
        {
            return explicitAssemblies.Distinct();
        }

        var assemblies = new HashSet<Assembly>(AppDomain.CurrentDomain.GetAssemblies().Where(IsScannable));
        var entryAssembly = Assembly.GetEntryAssembly();
        if (entryAssembly != null)
        {
            assemblies.Add(entryAssembly);
        }

        return assemblies;
    }

    private static bool IsScannable(Assembly assembly)
    {
        return !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location);
    }

    private static IEnumerable<Type> GetTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.Where(type => type != null)!;
        }
    }
}
