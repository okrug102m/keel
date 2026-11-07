using System;
using System.Windows;
using Shuriken.Monitoring;

namespace FragmentManager.Shuriken
{
  public static class ShurikenApplicationExt
  {
    private static ApplicationMonitorScope? applicationMonitorScope;

    /// <summary>Enables Shuriken property monitoring for the application.</summary>
    public static void UseShuriken(this ConfigurableApplication app)
    {
      if (app == null)
        throw new ArgumentNullException(nameof(app));
      if (applicationMonitorScope != null)
        throw new InvalidOperationException("Shuriken is already initialized for this application.");

      applicationMonitorScope = new ApplicationMonitorScope(new WpfNotificationContext(app.Dispatcher));
      app.Exit += AppOnExit;
    }

    private static void AppOnExit(object? sender, ExitEventArgs e)
    {
      applicationMonitorScope?.Dispose();
      applicationMonitorScope = null;

      if (sender is Application application)
        application.Exit -= AppOnExit;
    }
  }
}
