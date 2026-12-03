using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Keel.Extensions.Views;
using Microsoft.Extensions.DependencyInjection;

namespace AvaloniaApp;

public partial class App : Keel.Hosting.ConfigurableApplication
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();

        this.UseKeelDataTemplates();

        // The demo keeps its texts in a table; a real application resolves a localizer from the container.
        Strings.Use(english: false);

        AppContainer!.GetRequiredService<ThemeService>().Apply();

        var window = new MainWindow
        {
            DataContext = AppContainer!.GetRequiredService<MainWindowViewModel>()
        };

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = window;
        }

        // The shell always opens; the route from the arguments serves checks and direct links.
        var navigation = AppContainer!.GetRequiredService<INavigationService>();
        navigation.NavigateTo<ShellViewModel>();

        if (SmokeRoute() is { } route && navigation.Current is ShellViewModel shell)
        {
            shell.OpenRoute(route);
        }
    }

    protected override void ConfigureServices(IServiceCollection services)
    {
        // Runtime settings are fixed once at startup: where a background failure goes and what text the
        // user sees. Screen types come from the generated registration, so no assembly scan is needed.
        services.ConfigureKeel(options => options.UnhandledError = TraceBackgroundError);
        services.AddSingleton<ThemeService>();

        // The module owns its screen, keyed fragment and service; the application names none of them.
        services.BindByName<AvaloniaApp.Modules.Orders.ModuleOrdersViewModel, AvaloniaApp.Modules.Orders.Views.ModuleOrdersView>();
        Keel.Generated.Orders.OrdersModuleExtensions.AddOrdersModule(services);
    }

    /// <summary>
    /// The registration the generator wrote for this assembly: screen types are known at compile time,
    /// so nothing is reflected at run time.
    /// </summary>
    protected override Keel.Abstractions.Runtime.IKeelRegistration? Registration => Keel.Generated.KeelRegistration.Instance;

    /// <summary>
    /// Route the run starts at: <c>--smoke</c> opens the first section, <c>--smoke=feed</c> opens that one.
    /// </summary>
    private static string? SmokeRoute()
    {
        var smoke = Environment
          .GetCommandLineArgs()
          .FirstOrDefault(argument => argument == "--smoke" || argument.StartsWith("--smoke=", StringComparison.Ordinal));

        if (smoke == null)
        {
            return null;
        }

        var separator = smoke.IndexOf('=', StringComparison.Ordinal);

        return separator < 0 ? "home" : smoke[(separator + 1)..];
    }

    private static void TraceBackgroundError(Exception exception) =>
      System.Diagnostics.Trace.WriteLine($"unhandled background error: {exception.Message}");
}
