using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Threading;

namespace Keel.Avalonia.Tests;

/// <summary>
/// Runs a test body on the headless Avalonia thread, sharing the single application instance the assembly
/// starts. Tests that need a real control tree or property system go through it.
/// </summary>
internal static class AvaloniaTestHost
{
    private static readonly HeadlessUnitTestSession Session =
      HeadlessUnitTestSession.GetOrStartForAssembly(typeof(AvaloniaTestHost).Assembly);

    public static void Run(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        _ = Session.Dispatch(
          () =>
          {
              if (Application.Current is TestApp { AppContainer: null } app)
              {
                  app.OnFrameworkInitializationCompleted();
              }

              action();

              return true;
          },
          CancellationToken.None).GetAwaiter().GetResult();
    }

    public static T Run<T>(Func<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        return Session.Dispatch(
          () =>
          {
              if (Application.Current is TestApp { AppContainer: null } app)
              {
                  app.OnFrameworkInitializationCompleted();
              }

              return action();
          },
          CancellationToken.None).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Puts <paramref name="content"/> into a shown window and runs a real layout pass, so a scroll viewer
    /// has an extent and a viewport. The caller closes the window; a test without this shows a layout that
    /// never happened, and every size stays zero.
    /// </summary>
    /// <param name="content">Root control of the window.</param>
    /// <param name="width">Width of the window.</param>
    /// <param name="height">Height of the window.</param>
    /// <returns>The shown window.</returns>
    public static Window Show(Control content, double width = 400, double height = 300)
    {
        ArgumentNullException.ThrowIfNull(content);

        var window = new Window { Width = width, Height = height, Content = content };
        window.Show();
        Relay();

        return window;
    }

    /// <summary>
    /// Runs the layout and render pass the headless platform skips in a unit test; call it after changing
    /// the tree so the pending measure and arrange are applied.
    /// </summary>
    public static void Relay()
    {
        AvaloniaHeadlessPlatform.ForceRenderTimerTick(2);
        Dispatcher.UIThread.RunJobs();
    }
}
