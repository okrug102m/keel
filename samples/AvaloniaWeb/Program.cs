using Avalonia;
using Avalonia.Browser;

namespace AvaloniaApp;

internal static class Program
{
    private static Task Main(string[] args) => BuildAvaloniaApp()
      .WithInterFont()
      .StartBrowserAppAsync("out");

    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<App>();
}
