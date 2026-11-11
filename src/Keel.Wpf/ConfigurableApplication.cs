using System.Windows;
using Keel.Extensions;
using Microsoft.Extensions.DependencyInjection;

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
    /// View model and fragment types found by assembly scanning. <c>UseKeelDataTemplates</c>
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
        if (AppContainer != null)
        {
            return;
        }

        var services = new ServiceCollection();
        ConfigureServices(services);
        // AddKeelWpf registers the core plus the dispatcher, the view factory, the dialog host and the
        // window service that need a WPF application.
        ViewModels = services.AddKeelWpf();
        AppContainer = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }
}
