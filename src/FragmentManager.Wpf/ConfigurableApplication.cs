using System;
using System.Windows;
using Autofac;
using FragmentManager.Extensions;

namespace FragmentManager
{
  /// <summary>
  /// WPF <see cref="Application"/> that owns the composition root. The container is built on
  /// startup and disposed on exit.
  /// </summary>
  public abstract class ConfigurableApplication : Application
  {
    /// <summary>Composition root. Available after <see cref="OnStartup"/> has run.</summary>
    public IContainer? AppContainer { get; internal set; }

    protected override void OnStartup(StartupEventArgs e)
    {
      if (AppContainer == null)
        this.BuildContainer(ConfigureContainer);

      base.OnStartup(e);
    }

    /// <summary>Registers application-specific services. Called once, before the container is built.</summary>
    protected virtual void ConfigureContainer(ContainerBuilder builder)
    {
    }

    protected override void OnExit(ExitEventArgs e)
    {
      AppContainer?.Dispose();
      AppContainer = null;
      base.OnExit(e);
    }
  }
}
