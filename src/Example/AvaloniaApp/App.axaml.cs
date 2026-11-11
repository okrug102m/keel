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
    }
}
