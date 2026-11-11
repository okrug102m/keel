# Начало работы

[English](../en/getting-started.md) · **Русский**

## Пакеты

Пакета два, каждый самодостаточный:

| Пакет | Целевая платформа | Что внутри |
|---|---|---|
| `Keel.Wpf` | `net10.0-windows` | Ядро (`Keel.dll`: абстракции, `BindableBase`, базовые модели, навигация, фрагменты, messenger, команды) и его генератор `[Observable]`/`[RelayCommand]`, WPF-корень приложения, связывание View и ViewModel, `TypeContent`/`KeyContent`, конвертеры, behaviors, триггеры, генератор `[DependencyProperty]`/`[AttachedProperty]`. |
| `Keel.Avalonia` | `net10.0` | То же ядро и тот же генератор, слой Avalonia и `[StyledProperty]`/`[DirectProperty]`/`[AttachedProperty]`. |

Проект ссылается на один пакет и получает ядро, оба генератора, платформенный слой и XML-доки;
единственная зависимость пакета — `Microsoft.Extensions.DependencyInjection` (у `Keel.Avalonia` ещё
`Avalonia`).

## Корень WPF-приложения

`App.xaml` использует корень Keel:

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
        base.OnStartup(e);                       // собирает DI-контейнер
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

## Корень Avalonia-приложения

```csharp
public partial class App : Keel.ConfigurableApplication
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();   // собирает DI-контейнер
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

## Первый экран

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

Атрибута `[View]` достаточно: `UseKeelDataTemplates()` регистрирует шаблон для каждой модели, найденной
сканером. Без атрибута работает соглашение `FooViewModel` → `FooView`, а для типа без вьюхи показывается
видимый fallback.

## Сканирование сборок

`AddKeelWpf()` / `AddKeelAvalonia()` регистрируют все `IViewModel`, `IFragment` и `IWindowViewModel` из
переданных сборок. Без аргументов сканируются entry assembly и загруженные сборки, которые ссылаются на
Keel. Если приложение состоит из нескольких сборок, передайте их явно:

```csharp
services.AddKeelWpf(typeof(App).Assembly, typeof(FeatureModule).Assembly);
```
