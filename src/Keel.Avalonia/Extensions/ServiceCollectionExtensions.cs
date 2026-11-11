using System.Reflection;
using Keel.Abstractions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Keel.Extensions;

/// <summary>
/// Composition of the Avalonia layer: the core services plus the ones that need a window system.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the core framework and the Avalonia implementation of the UI dispatcher, the view factory,
    /// the dialog host and the window service.
    /// </summary>
    /// <returns>The view model and fragment types found by the scan, used to build data templates.</returns>
    public static IReadOnlyList<Type> AddKeelAvalonia(this IServiceCollection services, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);

        var types = services.AddKeel(assemblies);

        services.Replace(ServiceDescriptor.Singleton<IUiDispatcher, UiDispatcher>());
        services.Replace(ServiceDescriptor.Singleton<IDialogHost, DialogHost>());
        services.TryAddSingleton<IViewFactory, ViewFactory>();
        services.TryAddSingleton<IWindowService, WindowService>();
        services.TryAddSingleton<IDialogService, DialogService>();

        return types;
    }
}
