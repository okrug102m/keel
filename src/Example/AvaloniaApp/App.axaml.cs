using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AvaloniaApp.Services;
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

        // Тексты лежат в таблице демо; реальное приложение берёт локализатор из контейнера.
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

        // Оболочка открывается всегда; маршрут из аргументов нужен проверке в CI и для прямых ссылок.
        var navigation = AppContainer!.GetRequiredService<INavigationService>();
        navigation.NavigateTo<ShellViewModel>();

        if (SmokeRoute() is { } route && navigation.Current is ShellViewModel shell)
        {
            shell.OpenRoute(route);
        }
    }

    protected override void ConfigureServices(IServiceCollection services)
    {
        // Настройки рантайма задаются один раз на старте: куда уходит ошибка фоновой операции и какой
        // текст получает пользователь. Типы экранов берутся из регистрации генератора, поэтому
        // сканирование сборок здесь не нужно.
        services.ConfigureKeel(options => options.UnhandledError = TraceBackgroundError);
        services.AddSingleton<ThemeService>();
    }

    /// <summary>
    /// Регистрация, которую генератор написал для этой сборки: типы экранов известны на компиляции,
    /// поэтому рефлексии в рантайме нет.
    /// </summary>
    protected override Keel.Abstractions.IKeelRegistration? Registration => Keel.Generated.KeelRegistration.Instance;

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
