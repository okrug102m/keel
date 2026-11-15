using System.Reflection;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Keel.Abstractions;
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
public abstract class ConfigurableApplication : Application, IKeelApplication
{
    /// <summary>
    /// Composition root. Available after <see cref="OnFrameworkInitializationCompleted"/> has run.
    /// </summary>
    public IServiceProvider? AppContainer { get; private set; }

    private EventHandler? _processExit;

    IServiceProvider? IKeelApplication.Services => AppContainer;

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

    /// <summary>
    /// Assemblies of plugins scanned in addition to the application types. The compile-time registration
    /// cannot see an assembly loaded at run time, so it is named here.
    /// </summary>
    protected virtual Assembly[] PluginAssemblies => [];

    /// <summary>
    /// Registration of the application types written by the Keel generator. Return
    /// <c>Keel.Generated.KeelRegistration.Instance</c> to register them without reflection, which is what
    /// trimming and NativeAOT need; <c>null</c> keeps the assembly scan.
    /// </summary>
    /// <remarks>Called once, before the provider is built.</remarks>
    protected virtual IKeelRegistration? Registration => null;

    /// <summary>
    /// Registers the framework and the application types and returns the ones the data templates are built
    /// from.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <returns>The view model and fragment types.</returns>
    protected virtual IReadOnlyList<Type> RegisterServices(IServiceCollection services)
    {
        return Registration is { } registration
          ? services.AddKeelAvalonia(registration, PluginAssemblies)
          : services.AddKeelAvalonia(PluginAssemblies);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        BuildContainer();

        if (ApplicationLifetime is IControlledApplicationLifetime lifetime)
        {
            lifetime.Exit += (_, _) => DisposeContainer();
        }

        // A phone has no exit event: the lifetime of a single view lives as long as the process, so the end of
        // the process is the only place where the container can still be disposed.
        _processExit = (_, _) => DisposeContainer();
        AppDomain.CurrentDomain.ProcessExit += _processExit;

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Builds the provider from <see cref="ConfigureServices"/> and the framework services, and scans the
    /// assemblies for view models. <see cref="OnFrameworkInitializationCompleted"/> calls it; tests call it
    /// directly, because the framework initialization cannot be triggered outside the framework.
    /// </summary>
    protected void BuildContainer()
    {
        if (AppContainer is not null)
        {
            return;
        }

        var services = new ServiceCollection();
        ConfigureServices(services);
        // AddKeelAvalonia registers the core plus the dispatcher, the view factory, the dialog host and
        // the window service that need an Avalonia application.
        ViewModels = RegisterServices(services);
        // Scopes are validated too: a view is created once from the root provider, so a scoped dependency of a
        // view would silently live as long as the application instead of failing here.
        AppContainer = services.BuildServiceProvider(
          new ServiceProviderOptions
          {
              ValidateOnBuild = true,
              ValidateScopes = true,
          });
    }

    private void DisposeContainer()
    {
        if (_processExit is not null)
        {
            AppDomain.CurrentDomain.ProcessExit -= _processExit;
            _processExit = null;
        }

        (AppContainer as IDisposable)?.Dispose();
        AppContainer = null;
    }
}
