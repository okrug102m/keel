using System.Diagnostics;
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
        // Настройки рантайма задаются один раз на старте: куда уходит ошибка фоновой операции и какой
        // текст получает пользователь. Типы экранов берутся из регистрации генератора, поэтому
        // сканирование сборок здесь не нужно.
        services.ConfigureKeel(options => options.UnhandledError = TraceBackgroundError);
        services.AddSingleton(_ => new MainWindow());
    }

    /// <summary>
    /// Регистрация, которую генератор написал для этой сборки: типы экранов известны на компиляции,
    /// поэтому рефлексии в рантайме нет.
    /// </summary>
    protected override Keel.Abstractions.IKeelRegistration? Registration => Keel.Generated.KeelRegistration.Instance;

    private static void TraceBackgroundError(Exception exception) =>
      Trace.WriteLine($"unhandled background error: {exception.Message}");
}
