using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AvaloniaApp.ViewModels;
using Keel.Abstractions;
using Keel.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace AvaloniaApp;

public partial class App : Keel.ConfigurableApplication
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();

        this.UseKeelDataTemplates();

        var window = new MainWindow
        {
            DataContext = AppContainer!.GetRequiredService<MainWindowViewModel>()
        };

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = window;
        }

        // A deterministic startup check for CI: open the feature gallery instead of waiting for a click.
        if (Environment.GetCommandLineArgs().Contains("--smoke"))
        {
            AppContainer!.GetRequiredService<INavigationService>()
              .NavigateTo<FeaturesViewModel>("smoke", saveHistory: true);
        }
    }

    protected override void ConfigureServices(IServiceCollection services)
    {
        // The runtime settings are set once at startup: where a background failure goes and what text
        // the user sees. Screen types come from the generator registration, so scanning assemblies
        // is not needed here.
        services.ConfigureKeel(options => options.UnhandledError = TraceBackgroundError);
    }

    /// <summary>
    /// The registration the generator wrote for this assembly: screen types are known at compile
    /// time, so there is no reflection at runtime.
    /// </summary>
    protected override Keel.Abstractions.IKeelRegistration? Registration => Keel.Generated.KeelRegistration.Instance;

    private static void TraceBackgroundError(Exception exception) =>
      System.Diagnostics.Trace.WriteLine($"unhandled background error: {exception.Message}");
}
