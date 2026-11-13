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
        // Настройки рантайма задаются один раз на старте: куда уходит ошибка фоновой операции и какой
        // текст получает пользователь. Типы экранов берутся из регистрации генератора, поэтому
        // сканирование сборок здесь не нужно.
        services.ConfigureKeel(options => options.UnhandledError = TraceBackgroundError);
    }

    /// <summary>
    /// Регистрация, которую генератор написал для этой сборки: типы экранов известны на компиляции,
    /// поэтому рефлексии в рантайме нет.
    /// </summary>
    protected override Keel.Abstractions.IKeelRegistration? Registration => Keel.Generated.KeelRegistration.Instance;

    private static void TraceBackgroundError(Exception exception) =>
      System.Diagnostics.Trace.WriteLine($"unhandled background error: {exception.Message}");
}
