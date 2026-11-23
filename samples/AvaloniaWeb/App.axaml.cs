using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using AvaloniaApp.Services;
using AvaloniaApp.ViewModels;
using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace AvaloniaApp;

/// <summary>
/// Application of the web head: the same <c>ConfigurableApplication</c> the desktop gallery uses. Only the
/// lifetime differs — a page gets a single view — and the ports are the web ones.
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

        // The demo keeps its texts in a table; a real application resolves a localizer from the container.
        Strings.Use(english: false);

        AppContainer!.GetRequiredService<ThemeService>().Apply();

        // The root model subscribes to the stack in its constructor, so it is created before the first
        // navigation: otherwise Current stays empty and the root shows a blank screen.
        var root = AppContainer!.GetRequiredService<WebRootViewModel>();

        // The shell always opens; the route from the page address serves checks and direct links.
        var navigation = AppContainer!.GetRequiredService<INavigationService>();
        navigation.NavigateTo<ShellViewModel>();

        if (ApplicationLifetime is ISingleViewApplicationLifetime single)
        {
            single.MainView = new MainView { DataContext = root };
        }

        if (SmokeRoute() is { } route && navigation.Current is ShellViewModel shell)
        {
            shell.OpenRoute(route);
        }
    }

    /// <summary>
    /// The web layer instead of the Avalonia one: the core plus dialogs as overlays, storage in localStorage,
    /// the back button of the tab and the notifications of the page.
    /// </summary>
    protected override IReadOnlyList<Type> RegisterServices(IServiceCollection services)
    {
        return Registration is { } registration
          ? services.AddKeelWeb(registration, PluginAssemblies)
          : services.AddKeelWeb(PluginAssemblies);
    }

    /// <inheritdoc />
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.ConfigureKeel(options => options.UnhandledError = TraceBackgroundError);
        services.AddSingleton<ThemeService>();
        // A section the desktop does not have; the rail builds it from what the head provides.
        services.AddSingleton<IShellSection>(new WebSection("L0360", "web"));
    }

    /// <summary>
    /// Registration that the generator wrote for this assembly: the screen types are known at compile time, so
    /// nothing is scanned at run time.
    /// </summary>
    protected override IKeelRegistration? Registration => Keel.Generated.KeelRegistration.Instance;

    /// <summary>
    /// Route the run starts at: <c>?smoke</c> opens the first section, <c>?smoke=feed</c> opens that one. The
    /// argument is the address of the page, which the boot script of the template passes on.
    /// </summary>
    private static string? SmokeRoute()
    {
        var arguments = string.Join(' ', Environment.GetCommandLineArgs());
        var marker = arguments.IndexOf("smoke=", StringComparison.Ordinal);

        if (marker < 0)
        {
            return null;
        }

        var value = arguments[(marker + "smoke=".Length)..];
        var end = value.IndexOfAny(['&', '#', ' ']);

        return end < 0 ? value : value[..end];
    }

    private static void TraceBackgroundError(Exception exception) =>
      System.Diagnostics.Trace.WriteLine($"unhandled background error: {exception.Message}");
}
