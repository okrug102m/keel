# Keel

[English](README.md) · **Русский**

Небольшой MVVM-каркас для WPF и Avalonia: навигация по экранам со стеком, кэшируемые фрагменты
(экраны-части с ключом), publish/subscribe-мессенджер, уведомления об изменении свойств и команды.

Никаких сторонних библиотек: единственная зависимость — `Microsoft.Extensions.DependencyInjection.Abstractions`.
Нет скрытого мониторинга, нет фоновых таймеров, нет рефлексии по геттерам свойств. `[Observable]` и
`[RelayCommand]` — это генератор исходников, который едет внутри пакета и работает на компиляции:
включать при старте нечего, в рантайме платить не за что.

| Сборка | Целевая платформа | Что внутри |
|---|---|---|
| `Keel` | `net10.0` | абстракции, `BindableBase`, базовые классы моделей, навигация, фрагменты, мессенджер, команды, генератор `[Observable]`/`[RelayCommand]` — **без зависимости от WPF** |
| `Keel.Wpf` | `net10.0-windows` | WPF-приложение `ConfigurableApplication`, шаблоны по `[View]`, `KeelContent` |
| `Keel.Avalonia` | `net10.0` | то же самое для Avalonia (12.x) |

Только .NET 10 и C# 14: каркас использует partial-свойства и современные API, а условной компиляции
под старые рантаймы в нём больше нет.

## Быстрый старт (WPF)

`App.xaml` — корень приложения берётся из сборки `Keel.Wpf`:

```xml
<keel:ConfigurableApplication x:Class="MyApp.App"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:keel="clr-namespace:Keel;assembly=Keel.Wpf" />
```

`App.xaml.cs`:

```csharp
public partial class App
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);                     // строит провайдер сервисов

        this.UseDataTemplatesBuilderByAttributes();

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

`OnStartup` собирает `IServiceProvider` из вашего `ConfigureServices` плюс сервисы каркаса и сканирует
стартовую сборку на реализации `IViewModel`, `IFragment` и `IWindowViewModel`.
`OnExit` диспозит провайдер, а тот уничтожает экраны, оставшиеся в стеке.

## Avalonia

Ядро, настройка DI, модель уведомлений и команды общие — отличаются только корень приложения и шаблоны.

```csharp
// App.axaml: <keel:ConfigurableApplication xmlns:keel="clr-namespace:Keel;assembly=Keel.Avalonia" ... />
public partial class App : Keel.ConfigurableApplication
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();   // строит провайдер сервисов

        this.UseDataTemplatesBuilderByAttributes();

        var window = new MainWindow
        {
            DataContext = AppContainer!.GetRequiredService<MainWindowViewModel>()
        };

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = window;
    }
}
```

`[View(typeof(TestView))]` превращается в `ViewDataTemplate` внутри `Application.DataTemplates`: `ContentControl`,
привязанный к экрану, сам рисует его view без дополнительной разметки. Провайдер диспозится по событию
`IControlledApplicationLifetime.Exit` и уничтожает экраны, оставшиеся в стеке.

Полный пример: `src/Example.Avalonia` (WPF-версия — `src/Example`). Его headless-тесты в
`tests/Keel.Avalonia.Tests` идут на Linux без дисплея.

## Уведомления об изменениях

`BindableBase` поднимает `PropertyChanged` только из `SetProperty` и только когда значение действительно
изменилось (`EqualityComparer<T>.Default`). Само свойство — одна строка: поле и сеттер дописывает генератор.

```csharp
public partial class ProgressViewModel : ViewModel
{
    [Observable]
    public partial double Progress { get; set; }
}
```

Что видит компилятор:

```csharp
private double progress = default!;

public partial double Progress
{
    get => progress;
    set => SetProperty(ref progress, value);
}
```

Включать нечего, опроса в фоне нет: ни `ApplicationMonitorScope`, ни таймера на 15 мс, ни рефлексии по геттерам.
Уведомление происходит ровно в момент присваивания нового значения, в том потоке, который его сделал.

Без генератора — на C# 12 и старше, где partial-свойств ещё нет, — свойство пишется руками:

```csharp
private double progress;

public double Progress
{
    get => progress;
    set => SetProperty(ref progress, value);   // значения равны — события нет
}
```

Если свойство вычисляется из других, поднимите уведомление вручную:

```csharp
public bool IsIdle => !IsRunning;

public bool IsRunning
{
    get => isRunning;
    set => SetProperty(ref isRunning, value, () => OnPropertyChanged(nameof(IsIdle)));
}
```

## Команды

Генератор превращает метод без параметров в команду:

```csharp
public partial class TestViewModel : Fragment
{
    [RelayCommand]
    private void Start() => Data.IsActiv = true;

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private async Task RefreshAsync() => await api.LoadAsync();

    public bool CanRefresh => !IsBusy;
}
```

`Start()` становится `StartCommand` (`RelayCommand`), `RefreshAsync()` — `RefreshCommand`
(`AsyncRelayCommand`). В `CanExecute` можно указать `bool`-свойство или метод без параметров,
возвращающий `bool`. Команда создаётся при первом обращении, поэтому модель с десятью командами
ничего не аллоцирует, пока UI их не запросит.

Без генератора те же команды пишутся напрямую:

```csharp
public RelayCommand StartCommand { get; }
public AsyncRelayCommand RefreshCommand { get; }

StartCommand = new RelayCommand(() => timer.Start(), () => !IsRunning);
RefreshCommand = new AsyncRelayCommand(RefreshAsync);
```

* `RelayCommand` / `RelayCommand<T>` — синхронные, `CanExecuteChanged` поднимается только вызовом
  `RaiseCanExecuteChanged()`.
* `AsyncRelayCommand` — запускает задачу и сразу возвращает управление; на время выполнения снимает
  `CanExecute`, поэтому второй клик не запустит параллельный прогон; ошибки отдаёт через `ExecutionFailed`.

## Навигация

```csharp
navigation.NavigateTo<HomeViewModel>();                      // заменяет всю историю
navigation.NavigateTo<DetailsViewModel>(saveHistory: true);  // оставляет текущий экран на паузе
navigation.CanGoBack;
navigation.Back();                                           // уничтожает текущий экран, возвращает предыдущий
```

`Back()` бросает `InvalidOperationException`, если возвращаться некуда. Каждый экран резолвится из
собственного scope, который диспозится вместе с экраном, поэтому scoped-зависимости (`IFragmentService`,
`IMessengerService`, ваши собственные) живут ровно столько же, сколько экран.

## Фрагменты

Фрагмент — это модель переиспользуемой части экрана. Она определяется своим типом (никаких ключей и
реестров) и живёт в scope того экрана, который её показывает:

```csharp
var chart = fragments.GetOrCreate<ChartViewModel>();   // создаёт один раз, OnCreated() на первом вызове
fragments.Require<ChartViewModel>();                   // бросает, если фрагмента ещё нет
fragments.TryGet<ChartViewModel>(out var existing);    // false вместо исключения
fragments.Remove<ChartViewModel>();                    // уничтожает; следующее обращение создаст новый
```

В XAML достаточно типа: `KeelContent` берёт фрагмент из своего scope и рисует его через шаблон `[View]`.

```xml
<keel:KeelContent Data="{x:Type vm:ChartViewModel}" />
```

Контрол достаёт `IFragmentService` из scope ближайшей модели (`IInternalManagedObject.Services`), поэтому
фрагмент принадлежит экрану, который его показывает, и умирает вместе с ним. Два экземпляра одной части —
это два класса (`LeftChartViewModel : ChartViewModel`, `RightChartViewModel : ChartViewModel`); компилятор
держит их разными, в отличие от строковых ключей.

`Fragments` — только для чтения, экземпляры в порядке создания.

## Мессенджер

```csharp
messenger.Subscribe<OrderUpdated>(OnOrderUpdated);   // слабая ссылка на `this`
messenger.Publish(new OrderUpdated(order));          // обработчики в вызывающем потоке
messenger.Unsubscribe<OrderUpdated>(OnOrderUpdated);
```

`Publish` работает по снимку списка подписчиков (подписаться или отписаться внутри обработчика безопасно),
вызывает все обработчики даже если один из них бросил исключение, а затем перебрасывает собранные исключения
одним `AggregateException`. Подписки держат цель слабо — забытый `Unsubscribe` не течёт, мёртвые записи
вычищаются при следующей публикации. Захватывающие лямбды отклоняются с `ArgumentException`: такой делегат
был бы собран сборщиком мусора сразу же.

## Жизненный цикл

| Колбэк | `ViewModel` (экраны) | `Fragment` (кэш) |
|---|---|---|
| `OnCreated` | после того как `NavigateTo` создал экран | на первом `GetOrCreate`/`KeelContent` для типа |
| `OnPause` | когда сверху положили другой экран | — |
| `OnResume` | когда `Back()` вернулся на экран | — |
| `OnDestroy` | после ухода экрана из стека | по `Remove<T>()`, при диспоузе scope или сервиса |

## Потоки

Каркас ничего не опрашивает и не блокирует. `SetProperty` поднимает событие в вызывающем потоке; WPF и
Avalonia сами маршалят обновления скалярных привязок в диспетчер, поэтому фоновый цикл может менять
привязанное свойство. А вот `ObservableCollection` и другие коллекции по-прежнему нужно менять в UI-потоке.
Долгая работа — это `AsyncRelayCommand` или `async`-метод с `await Task.Delay` / `await` ввода-вывода;
никогда `Task.Wait()` и `Task.Delay(...).Wait()` — они блокируют поток пула.

## Внедрение зависимостей

Точка сборки — `Microsoft.Extensions.DependencyInjection`:

* `ConfigureServices(IServiceCollection)` — ваши регистрации; выполняются до сборки провайдера.
* Сервисы каркаса добавляются через `TryAdd…`, поэтому ваши реализации побеждают.
* Время жизни: `INavigationService` — singleton, `IFragmentService` / `IMessengerService` — scoped
  (один на scope экрана), реализации `IFragment` — transient, `IViewModel` — scoped,
  `IWindowViewModel` — singleton.
* Сканирование сборок явное: `AddKeel(typeof(App).Assembly)` либо, по умолчанию, стартовая сборка плюс всё,
  что уже загружено. `ForceLoadAssemblies()` нужен перед стартом только если ваши модели лежат в сборке,
  которую пока никто не загрузил.
* `AppContainer` — обычный `IServiceProvider`: `GetRequiredService<T>()`, `CreateScope()`, никакого
  специфичного API контейнера учить не нужно.
* Провайдер собирается с `ValidateOnBuild`: отсутствующая зависимость падает при старте, а не при первой навигации.

## Переход с 4.x

5.0 — релиз «типы вместо строк», слоя совместимости нет.

* Фрагменты определяются типом: `CreateFragment<T>("key")` → `GetOrCreate<T>()`, `SetFragment` удалён,
  `RemoveFragment("key")` → `Remove<T>()`, `Fragments["key"]` → `Require<T>()` / `TryGet<T>()`.
  `Fragments` теперь `IReadOnlyCollection<IFragment>`.
* `<ContentControl Content="{Binding FragmentService.Fragments[chart]}" />` →
  `<keel:KeelContent Data="{x:Type vm:ChartViewModel}" />`. Свойство `IFragmentService` в модели экрана
  больше не нужно, и создавать ничего в конструкторе не надо: фрагмент появляется на первом рендере и
  живёт столько же, сколько scope экрана.
* `IInternalManagedObject` отдаёт `Services` — scope, из которого создан объект. `ManagedObject` (новый
  базовый класс `ViewModel`, `Fragment`, `WindowViewModel`) его реализует; модель, созданная вручную вне
  контейнера, ничего не резолвит и говорит об этом явно.
* Целевые платформы: `net462`, `net8.0` и `net10.0` убраны, остался только `net10.0` (`net10.0-windows`
  для WPF) — C# 14 доступен всегда, а `Guards` и `#if`-обвязка больше не нужны.

## Переход с 3.x

* Библиотека переименована из `FragmentManager` в `Keel`; пакет 3.x остаётся в NuGet и заморожен.
  Соответственно изменились пространства имён, сборки и идентификаторы пакетов.
* `Keel.Wpf` (новый пакет) содержит WPF-слой; ядро не зависит от UI. Поправьте `assembly=` в `App.xaml`.
* `Autofac` → `Microsoft.Extensions.DependencyInjection`: `ConfigureContainer(ContainerBuilder)` стал
  `ConfigureServices(IServiceCollection)`, `AppContainer.Resolve<T>()` — `AppContainer.GetRequiredService<T>()`,
  `ILifetimeScope` — `IServiceScopeFactory` / `IServiceProvider`.
* `Shuriken` убран; `ObservableViewModel` / `ObservableFragment` → `ViewModel` / `Fragment`,
  `UseShuriken()` удалён.
* `[Observable]` остался, но теперь это генератор на компиляции, а не рантайм-плетение: свойство
  объявляется как `public partial T Name { get; set; }`, класс — `partial` (C# 13+,
  `<LangVersion>latest</LangVersion>`). Атрибута на классе нет, опроса нет, рефлексии нет.
* `Shuriken.Command` / `AsyncCommand` → `[RelayCommand]` на методе без параметров, возвращающем
  `void` или `Task`; имя свойства — имя метода без `Async` плюс `Command`.
* Цикл мониторинга свойств раз в 15 мс тоже убран: уведомления поднимают сеттеры.
* `INavigationService.OnNavigated` → `Navigated`; добавлен `CanGoBack`.
* `Back()` на корневом экране бросает `InvalidOperationException` (раньше был `NullReferenceException`).
* `IFragmentService` вызывает `OnCreated()` ровно один раз и не оставляет `null` в кэше, поэтому `Dispose`
  не может упасть на удалённой записи.
* `IMessengerService.Publish` изолирует исключения, потокобезопасен, подписки слабые.
* Перегрузки `BindableBase.SetProperty(Action<T>, …)` удалены; `OnPropertyChanged` — protected.
* `ConfigurableApplication` строит провайдер в `OnStartup`, `AppContainer` допускает `null`.
* У 4.x целевые платформы были `net462`, `net8.0` и `net10.0`; 5.0 требует `net10.0`.

## Сборка и тесты

```bash
dotnet build
dotnet test tests/Keel.Tests/Keel.Tests.csproj
```

```bash
dotnet test tests/Keel.Avalonia.Tests/Keel.Avalonia.Tests.csproj   # headless Avalonia, любая ОС
```

Тесты ядра идут на любой ОС. WPF-проекты собираются на Linux/macOS благодаря `EnableWindowsTargeting`
(уже включён в `Directory.Build.props`); для запуска примеров WPF и Avalonia нужен десктоп-сеанс
(Windows, Linux с X11/Wayland или macOS).

## Лицензия

MIT — см. [LICENSE](LICENSE).
