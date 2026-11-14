using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AvaloniaMobile.ViewModels;
using Keel.Abstractions;
using Keel.Extensions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AvaloniaMobile;

/// <summary>
/// Application of the head: the same <c>ConfigurableApplication</c> the desktop gallery uses. Only the lifetime
/// differs — a phone gets the single view instead of the main window.
/// </summary>
public partial class App : Keel.ConfigurableApplication
{
    /// <inheritdoc />
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();

        this.UseKeelDataTemplates();

        if (ApplicationLifetime is ISingleViewApplicationLifetime single)
        {
            single.MainView = new MainView
            {
                DataContext = AppContainer!.GetRequiredService<MainViewModel>(),
            };
        }
    }

    /// <summary>
    /// Registration that the generator wrote for this assembly: the screen types are known at compile time, so
    /// nothing is scanned at run time.
    /// </summary>
    protected override IKeelRegistration? Registration => Keel.Generated.KeelRegistration.Instance;

    /// <inheritdoc />
    protected override void ConfigureServices(IServiceCollection services)
    {
        // Оба мобильных порта — PiP и уведомления — нуждаются в запущенной activity. Она уже создана:
        // контейнер собирается внутри base.OnCreate, а activity записывает себя до этого вызова.
        services.AddKeelAndroid(MainActivity.Current!);

        // На телефоне нет отдельных окон: диалог рисуется оверлеем в корне приложения.
        services.Replace(ServiceDescriptor.Singleton<IDialogHost, OverlayDialogHost>());
    }
}
