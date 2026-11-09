using System;
using System.Collections.Generic;
using System.Windows;
using FragmentManager.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace FragmentManager
{
  /// <summary>
  /// WPF <see cref="Application"/> that owns the composition root. The service provider is built on
  /// startup and disposed on exit, which destroys every screen left on the navigation stack.
  /// </summary>
  public abstract class ConfigurableApplication : Application
  {
    /// <summary>Composition root. Available after <see cref="Application.OnStartup"/> has run.</summary>
    public IServiceProvider? AppContainer { get; private set; }

    /// <summary>
    /// View model and fragment types found by assembly scanning. <see cref="ApplicationDataTemplatesBuilderExt.UseDataTemplatesBuilderByAttributes"/>
    /// turns the ones marked with <see cref="Attributes.ViewAttribute"/> into data templates.
    /// </summary>
    public IReadOnlyList<Type> ViewModels { get; private set; } = Array.Empty<Type>();

    protected override void OnStartup(StartupEventArgs e)
    {
      if (AppContainer == null)
        BuildContainer();

      base.OnStartup(e);
    }

    /// <summary>Registers application-specific services. Called once, before the provider is built.</summary>
    protected virtual void ConfigureServices(IServiceCollection services)
    {
    }

    protected override void OnExit(ExitEventArgs e)
    {
      (AppContainer as IDisposable)?.Dispose();
      AppContainer = null;
      base.OnExit(e);
    }

    private void BuildContainer()
    {
      var services = new ServiceCollection();
      ConfigureServices(services);
      ViewModels = services.AddFragmentManager();
      AppContainer = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }
  }
}
