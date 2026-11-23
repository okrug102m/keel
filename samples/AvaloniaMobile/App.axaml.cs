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
        // Both mobile ports — PiP and notifications — need a running activity. It already exists:
        // the container is built inside base.OnCreate, and the activity registers itself before that call.
        services.AddKeelAndroid(MainActivity.Current!);

        // A phone has no separate windows: a dialog is drawn as an overlay in the application root.
        services.Replace(ServiceDescriptor.Singleton<IDialogHost, OverlayDialogHost>());
    }
}
