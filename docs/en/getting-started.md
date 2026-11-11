# Getting started

**English** · [Русский](../ru/getting-started.md)

## Packages

Two packages, each self-contained:

| Package | Target | Contents |
|---|---|---|
| `Keel.Wpf` | `net10.0-windows` | The core (`Keel.dll`: abstractions, `BindableBase`, base view models, navigation, fragments, messenger, commands) and its `[Observable]`/`[RelayCommand]` generator, the WPF application root, view model ↔ view binding, `TypeContent`/`KeyContent`, converters, behaviors, triggers, and the `[DependencyProperty]`/`[AttachedProperty]` generator. |
| `Keel.Avalonia` | `net10.0` | The same core and generator, with the Avalonia layer and `[StyledProperty]`/`[DirectProperty]`/`[AttachedProperty]`. |

A project references one package and gets the core, both generators, the platform layer and the XML docs;
the only package dependency is `Microsoft.Extensions.DependencyInjection` (`Keel.Avalonia` also depends on
`Avalonia`).

## WPF application root

`App.xaml` uses the Keel root:

```xml
<keel:ConfigurableApplication x:Class="MyApp.App"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:keel="clr-namespace:Keel;assembly=Keel.Wpf" />
```

```csharp
public partial class App
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);                       // builds the DI container
        this.UseKeelDataTemplates();             // [View] -> DataTemplate

        var services = AppContainer!;
        MainWindow = services.GetRequiredService<MainWindow>();
        MainWindow.DataContext = services.GetRequiredService<ShellViewModel>();
        MainWindow.Show();
    }

    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton(_ => new MainWindow());
    }
}
```

## Avalonia application root

```csharp
public partial class App : Keel.ConfigurableApplication
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();   // builds the DI container
        this.UseKeelDataTemplates();

        var window = new MainWindow
        {
            DataContext = AppContainer!.GetRequiredService<MainWindowViewModel>()
        };

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = window;
        }
    }
}
```

## First screen

```csharp
[View(typeof(HomeView))]
public partial class HomeViewModel : ViewModel
{
    [Observable]
    public partial int Count { get; set; }

    [RelayCommand]
    private void Start() => Count++;
}
```

The `[View]` attribute is enough: `UseKeelDataTemplates()` registers a data template for every view model
found by the scan. Without the attribute the `FooViewModel` → `FooView` convention is used, and a type
without a view gets a visible fallback view.

## Assembly scanning

`AddKeelWpf()` / `AddKeelAvalonia()` register every `IViewModel`, `IFragment` and `IWindowViewModel` found
in the assemblies you pass. Without arguments the scan covers the entry assembly plus the loaded assemblies
that reference Keel. Pass the assemblies explicitly when the application has several:

```csharp
services.AddKeelWpf(typeof(App).Assembly, typeof(FeatureModule).Assembly);
```
