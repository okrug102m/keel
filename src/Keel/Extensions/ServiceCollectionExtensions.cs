using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Keel.Abstractions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Keel.Extensions;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Same as <see cref="AddKeel(IServiceCollection, Assembly[])"/> and applies the runtime settings the
    /// application names once at startup.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="configure">Fills the values that are copied into <see cref="KeelRuntime"/>.</param>
    /// <param name="assemblies">Assemblies to scan; the default is the entry assembly and its Keel users.</param>
    /// <returns>The discovered view model and fragment types, used to build data templates.</returns>
    public static IReadOnlyList<Type> AddKeel(
      this IServiceCollection services,
      Action<KeelOptions> configure,
      params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(configure);

        var options = new KeelOptions();
        configure(options);
        options.Apply();

        return services.AddKeel(assemblies);
    }

    /// <summary>
    /// Registers the framework services and every <see cref="IViewModel"/>, <see cref="IFragment"/> and
    /// <see cref="IWindowViewModel"/> found in the given assemblies (the entry assembly and the loaded
    /// assemblies that reference Keel by default).
    /// </summary>
    /// <returns>The discovered view model and fragment types, used to build data templates.</returns>
    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2072",
      Justification = "The scanned types are registered as they are; a trimmed app roots its view models explicitly.")]
    public static IReadOnlyList<Type> AddKeel(
      this IServiceCollection services,
      params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<INavigationService, NavigationService>();
        // Overridden by the platform packages: the core has no UI thread of its own.
        services.TryAddSingleton<IUiDispatcher, ImmediateUiDispatcher>();
        // Sizes and positions of windows live outside the UI: JSON in the user's application data folder.
        services.TryAddSingleton<IWindowPlacementStore, JsonWindowPlacementStore>();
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
        // Replaced by the mobile packages: the desktop has no system picture-in-picture.
        services.TryAddSingleton<IPictureInPictureHost, UnsupportedPictureInPictureHost>();

        var types = ScanTypes(assemblies);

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

    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2072",
      Justification = "The type comes from the assembly scan; a trimmed app roots its view models explicitly.")]
    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2067",
      Justification = "The type comes from the assembly scan; a trimmed app roots its view models explicitly.")]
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

        var keel = typeof(IViewModel).Assembly.GetName().Name;

        // Scanning every assembly in the domain (System.*, UI frameworks, NuGet dependencies) is slow and
        // can only ever find framework types in assemblies that reference Keel, so the default scan is
        // limited to them plus the entry assembly.
        var assemblies = new HashSet<Assembly>(
          AppDomain.CurrentDomain.GetAssemblies().Where(assembly => IsScannable(assembly) && ReferencesKeel(assembly, keel)));

        var entryAssembly = Assembly.GetEntryAssembly();
        if (entryAssembly != null)
        {
            assemblies.Add(entryAssembly);
        }

        return assemblies;
    }

    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2026",
      Justification = "The reference list is used only to narrow the assembly scan; a trimmed app roots its view models explicitly.")]
    private static bool ReferencesKeel(Assembly assembly, string? keel)
    {
        if (keel == null)
        {
            return false;
        }

        try
        {
            return assembly.GetReferencedAssemblies()
              .Any(reference => string.Equals(reference.Name, keel, StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception exception) when (exception is NotSupportedException or FileNotFoundException)
        {
            return false;
        }
    }

    [UnconditionalSuppressMessage(
      "SingleFile",
      "IL3000",
      Justification = "The location is checked only to skip dynamic assemblies; an empty location is exactly the case to skip.")]
    private static bool IsScannable(Assembly assembly)
    {
        return !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location);
    }

    /// <summary>
    /// Scans the assemblies and returns the candidate types. Trimming cannot see through reflection, so a
    /// trimmed application has to keep its view models and fragments rooted.
    /// </summary>
    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2026",
      Justification = "Assembly scanning is the contract of AddKeel; a trimmed app roots its view models explicitly.")]
    private static Type[] ScanTypes(Assembly[] assemblies)
    {
        var candidates = new List<Type>();

        foreach (var assembly in CandidateAssemblies(assemblies))
        {
            try
            {
                candidates.AddRange(assembly.GetTypes());
            }
            catch (ReflectionTypeLoadException exception)
            {
                candidates.AddRange(exception.Types.Where(type => type != null)!);
            }
        }

        return candidates
          .Where(IsInstantiable)
          .OrderBy(type => type.FullName, StringComparer.Ordinal)
          .ToArray();
    }
}
