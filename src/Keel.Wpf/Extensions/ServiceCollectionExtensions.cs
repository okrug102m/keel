using System.Reflection;
using Keel.Abstractions;
using Keel.Extensions;
using Keel.Services;
using Keel.Wpf.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Keel.Wpf.Extensions;

/// <summary>
/// Composition of the WPF layer: the core services plus the ones that need a window system.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the core framework and the WPF implementation of the UI dispatcher, the view factory, the
    /// dialog host and the window service.
    /// </summary>
    /// <returns>The view model and fragment types found by the scan, used to build data templates.</returns>
    public static IReadOnlyList<Type> AddKeelWpf(this IServiceCollection services, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);

        var types = services.AddKeel(assemblies);

        services.Replace(ServiceDescriptor.Singleton<IUiDispatcher, WpfUiDispatcher>());
        services.Replace(ServiceDescriptor.Singleton<IDialogHost, WpfDialogHost>());
        services.TryAddSingleton<IViewFactory, WpfViewFactory>();
        services.TryAddSingleton<IWindowService, WpfWindowService>();
        services.TryAddSingleton<IDialogService, DialogService>();

        return types;
    }
}
