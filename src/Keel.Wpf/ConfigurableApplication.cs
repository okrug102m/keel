using System.Windows;
using Keel.Abstractions;
using Keel.Extensions;
using Keel.Wpf.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Keel;

/// <summary>
/// WPF <see cref="Application"/> that owns the composition root. The service provider is built on
/// startup and disposed on exit, which destroys every screen left on the navigation stack.
/// </summary>
public abstract class ConfigurableApplication : Application
{
    /// <summary>
    /// Composition root. Available after <see cref="Application.OnStartup"/> has run.
    /// </summary>
    public IServiceProvider? AppContainer { get; private set; }

    /// <summary>
    /// View model and fragment types found by assembly scanning. <see cref="ApplicationDataTemplatesBuilderExt.UseDataTemplatesBuilderByAttributes"/>
    /// turns the ones marked with <see cref="Attributes.ViewAttribute"/> into data templates.
    /// </summary>
    public IReadOnlyList<Type> ViewModels { get; private set; } = Array.Empty<Type>();

    protected override void OnStartup(StartupEventArgs e)
    {
        if (AppContainer == null)
        {
            BuildContainer();
        }

        base.OnStartup(e);
    }

    /// <summary>
    /// Registers application-specific services. Called once, before the provider is built.
    /// </summary>
    protected virtual void ConfigureServices(IServiceCollection services)
    {
    }

    protected override void OnExit(ExitEventArgs e)
    {
        (AppContainer as IDisposable)?.Dispose();
        AppContainer = null;
        base.OnExit(e);
    }

    /// <summary>
    /// Builds the provider from <see cref="ConfigureServices"/> and the framework services, and scans the
    /// assemblies for view models. <see cref="Application.OnStartup"/> calls it; tests call it directly,
    /// because <see cref="StartupEventArgs"/> cannot be constructed outside the framework.
    /// </summary>
    protected void BuildContainer()
    {
        var services = new ServiceCollection();
        ConfigureServices(services);
        ViewModels = services.AddKeel();
        // The messenger dispatches to the UI thread through this, so it replaces the immediate default.
        services.Replace(ServiceDescriptor.Singleton<IUiDispatcher, WpfUiDispatcher>());
        services.Replace(ServiceDescriptor.Singleton<IDialogHost, WpfDialogHost>());
        AppContainer = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }
}
