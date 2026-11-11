using System.Windows;
using Keel.Abstractions;
using Keel.Extensions;
using Microsoft.Extensions.DependencyInjection;
using WpfApp.ViewModels;

namespace WpfApp;

/// <summary>
/// Application root: builds the container, registers the views and shows the main window.
/// </summary>
public partial class App
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        this.UseKeelDataTemplates();

        var container = AppContainer!;
        MainWindow = container.GetRequiredService<MainWindow>();
        MainWindow.DataContext = container.GetRequiredService<MainFragmentViewModel>();
        MainWindow.Show();

        // A deterministic startup check for CI: open the feature gallery instead of waiting for a click.
        if (e.Args.Contains("--smoke"))
        {
            container.GetRequiredService<INavigationService>()
              .NavigateTo<FeaturesViewModel>("smoke", saveHistory: true);
        }
    }

    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton(_ => new MainWindow());
    }
}
