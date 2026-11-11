using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Keel.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel;

/// <summary>
/// Avalonia <see cref="Application"/> that owns the composition root. The service provider is built
/// during framework initialization and disposed when the application exits, which destroys every
/// screen left on the navigation stack.
/// </summary>
/// <remarks>
/// Call <c>base.OnFrameworkInitializationCompleted()</c> first: it builds the provider, so
/// <see cref="AppContainer"/> is ready for the code that follows.
/// </remarks>
public abstract class ConfigurableApplication : Application
{
    /// <summary>
    /// Composition root. Available after <see cref="OnFrameworkInitializationCompleted"/> has run.
    /// </summary>
    public IServiceProvider? AppContainer { get; private set; }

    /// <summary>
    /// View model and fragment types found by assembly scanning.
    /// <c>UseKeelDataTemplates</c> turns the ones
    /// marked with <see cref="Keel.Attributes.ViewAttribute"/> into data templates.
    /// </summary>
    public IReadOnlyList<Type> ViewModels { get; private set; } = Array.Empty<Type>();

    /// <summary>
    /// Registers application-specific services. Called once, before the provider is built.
    /// </summary>
    protected virtual void ConfigureServices(IServiceCollection services)
    {
    }

    public override void OnFrameworkInitializationCompleted()
    {
        BuildContainer();

        if (ApplicationLifetime is IControlledApplicationLifetime lifetime)
        {
            lifetime.Exit += (_, _) => DisposeContainer();
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Builds the provider from <see cref="ConfigureServices"/> and the framework services, and scans the
    /// assemblies for view models. <see cref="OnFrameworkInitializationCompleted"/> calls it; tests call it
    /// directly, because the framework initialization cannot be triggered outside the framework.
    /// </summary>
    protected void BuildContainer()
    {
        if (AppContainer != null)
        {
            return;
        }

        var services = new ServiceCollection();
        ConfigureServices(services);
        // AddKeelAvalonia registers the core plus the dispatcher, the view factory, the dialog host and
        // the window service that need an Avalonia application.
        ViewModels = services.AddKeelAvalonia();
        AppContainer = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }

    private void DisposeContainer()
    {
        (AppContainer as IDisposable)?.Dispose();
        AppContainer = null;
    }
}
