# Getting started

[English](getting-started.md) · [Русский](../ru/getting-started.md)

## Packages

| Package | Target | Contents |
|---|---|---|
| `Keel` | `net10.0` | Abstractions, `BindableBase`, base view models, navigation, fragments, messenger, commands, `[Observable]`/`[RelayCommand]` generator. No UI dependency. |
| `Keel.Wpf` | `net10.0-windows` | WPF application root, view discovery, `TypeContent`/`KeyContent`, converters, behaviors, triggers, `[DependencyProperty]`/`[AttachedProperty]` generator. |
| `Keel.Avalonia` | `net10.0` | The same layer for Avalonia, with `[StyledProperty]`/`[DirectProperty]`/`[AttachedProperty]`. |
| `Keel.Testing` | `net10.0` | Test doubles: recording dispatcher, dialog host, navigation recorder. |
| `Keel.Analyzers` | analyzer | CommunityToolkit.Mvvm migration diagnostics and a code fix. |

The generators ship inside `Keel`, `Keel.Wpf` and `Keel.Avalonia`; no extra package is required.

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
