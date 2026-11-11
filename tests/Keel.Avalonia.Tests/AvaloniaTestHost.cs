using Avalonia;
using Avalonia.Headless;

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
}
