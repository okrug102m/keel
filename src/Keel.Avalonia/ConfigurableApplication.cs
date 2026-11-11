using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Keel.Abstractions;
using Keel.Avalonia.Services;
using Keel.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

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
    /// <see cref="AvaloniaDataTemplatesBuilderExt.UseDataTemplatesBuilderByAttributes"/> turns the ones
    /// marked with <see cref="Attributes.ViewAttribute"/> into data templates.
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
        if (AppContainer == null)
        {
            var services = new ServiceCollection();
            ConfigureServices(services);
            ViewModels = services.AddKeel();
            // The messenger dispatches to the UI thread through this, so it replaces the immediate default.
            services.Replace(ServiceDescriptor.Singleton<IUiDispatcher, AvaloniaUiDispatcher>());
            services.Replace(ServiceDescriptor.Singleton<IDialogHost, AvaloniaDialogHost>());
            AppContainer = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
        }

        if (ApplicationLifetime is IControlledApplicationLifetime lifetime)
        {
            lifetime.Exit += (_, _) => DisposeContainer();
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void DisposeContainer()
    {
        (AppContainer as IDisposable)?.Dispose();
        AppContainer = null;
    }
}
