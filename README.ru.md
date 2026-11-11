# Keel

[English](README.md) · **Русский**

Небольшой MVVM-фреймворк для WPF и Avalonia: экраны со стеком навигации, кэшируемые фрагменты,
мессенджер с подписками, уведомления об изменениях и команды.

Одна зависимость — `Microsoft.Extensions.DependencyInjection.Abstractions` — и ничего, что работает
за спиной: ни мониторинга, ни таймеров, ни рефлексии по геттерам. `[Observable]` и `[RelayCommand]`
реализованы генератором исходников, который едет внутри пакета и работает на компиляции: включать при
старте нечего, в рантайме платить не за что.

| Сборка | Целевая платформа | Что внутри |
|---|---|---|
| `Keel` | `net10.0` | абстракции, `BindableBase`, базовые классы моделей, навигация, фрагменты, мессенджер, команды, генератор `[Observable]`/`[RelayCommand]` — **без зависимости от WPF** |
| `Keel.Wpf` | `net10.0-windows` | WPF-приложение `ConfigurableApplication`, шаблоны по `[View]`, `TypeContent` и `KeyContent` |
| `Keel.Avalonia` | `net10.0` | то же самое для Avalonia 12 |

Только .NET 10 и C# 14: partial-свойства, `ArgumentNullException.ThrowIfNull` и прочие современные API,
никакой условной компиляции под старые рантаймы.

## Быстрый старт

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
        base.OnStartup(e);                     // собирает провайдер сервисов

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

`OnStartup` собирает `IServiceProvider` из вашего `ConfigureServices` и сервисов фреймворка и сканирует
стартовую сборку на реализации `IViewModel`, `IFragment` и `IWindowViewModel`. `OnExit` освобождает
провайдер — вместе с ним уничтожаются экраны, оставшиеся в стеке.

## Avalonia

Ядро, настройка DI, модель уведомлений и команды общие; отличаются только корень приложения и шаблоны.

```csharp
// App.axaml: <keel:ConfigurableApplication xmlns:keel="clr-namespace:Keel;assembly=Keel.Avalonia" ... />
public partial class App : Keel.ConfigurableApplication
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();   // собирает провайдер сервисов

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

`[View(typeof(TestView))]` превращается в `ViewDataTemplate` в `Application.DataTemplates`, поэтому
`ContentControl`, привязанный к экрану, рисует его вьюху без дополнительной разметки. Провайдер
освобождается на `IControlledApplicationLifetime.Exit` — вместе с ним уничтожаются экраны в стеке.

## Модели

`ManagedObject` — базовый класс всего, что создаёт фреймворк: он держит scope, из которого объект
получен (`Services`), и колбэки жизненного цикла.

| Тип | Назначение |
|---|---|
| `ViewModel` | экран, живущий в стеке навигации |
| `WindowViewModel` | корневая модель окна, создаётся один раз на приложение |
| `Fragment` | переиспользуемая часть экрана, кэшируется в scope этого экрана |

`Services` — это scope экрана: из него можно получить любую зависимость, и он освобождается вместе с
экраном.

## Уведомления об изменениях

`BindableBase` поднимает `PropertyChanged` только из `SetProperty` и только когда значение реально
изменилось (`EqualityComparer<T>.Default`). Само свойство — одна строка, бэкинг-поле и сеттер пишет
генератор:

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

Уведомление происходит ровно тогда, когда сеттер получил новое значение, и в том потоке, который
вызвал сеттер. Если писать руками — ничего не ломается:

```csharp
private double progress;

public double Progress
{
    get => progress;
    set => SetProperty(ref progress, value);   // для равного значения события нет
}
```

Свойство, вычисляемое из других, поднимается явно:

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
    private void Start() => Data.IsActive = true;

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private async Task RefreshAsync() => await api.LoadAsync();

    public bool CanRefresh => !IsBusy;
}
```

`Start()` становится `StartCommand` (`RelayCommand`), `RefreshAsync()` — `RefreshCommand`
(`AsyncRelayCommand`). `CanExecute` принимает `bool`-свойство или метод без параметров, возвращающий
`bool`, и пересчитывается, когда модель поднимает для него `PropertyChanged`. Команда создаётся при
первом обращении, поэтому модель с десятью командами ничего не выделяет, пока UI их не попросит.

Без генератора те же команды пишутся напрямую:

```csharp
public RelayCommand StartCommand { get; } = new(() => timer.Start(), () => !IsRunning);
public AsyncRelayCommand RefreshCommand { get; }
```

* `RelayCommand` / `RelayCommand<T>` — синхронные, `CanExecuteChanged` поднимается только вызовом
  `RaiseCanExecuteChanged()`.
* `AsyncRelayCommand` — запускает задачу и сразу возвращается; на время работы отключает себя, поэтому
  второй клик не запустит параллельный прогон; ошибки отдаёт через `ExecutionFailed`.

Неправильное использование — ошибка компиляции, а не сюрприз в рантайме: не-`partial` класс, свойство
без сеттера, метод с параметрами дают диагностики `KEEL001`…`KEEL012`.

## Навигация

```csharp
navigation.NavigateTo<HomeViewModel>();                      // заменяет всю историю
navigation.NavigateTo<DetailsViewModel>(saveHistory: true);  // оставляет текущий экран на паузе
navigation.CanGoBack;
navigation.Back();                                           // уничтожает текущий экран и возвращает предыдущий
```

`Back()` бросает `InvalidOperationException`, если возвращаться некуда. Каждый экран получается из
своего scope, который освобождается вместе с экраном, поэтому scoped-зависимости (`IFragmentService`,
`IMessengerService`, ваши собственные) живут ровно столько же, сколько экран.

Навигацию решает экран, а не его часть. Фрагмент публикует намерение, а экран, который его показывает,
решает, куда идти, — так часть не зависит от экрана, в который её поставили:

```csharp
// во фрагменте
[RelayCommand]
private void Open() => messenger.Publish(new OrderOpened(orderId));

// в экране, который его хостит
messenger.Subscribe<OrderOpened>(e => navigation.NavigateTo<OrderViewModel>(saveHistory: true));
```

## Фрагменты

Фрагмент — модель переиспользуемой части экрана. Он живёт в scope экрана, который его показывает, и
определяется двумя способами.

**По типу** — один экземпляр на тип на экран, создаётся при первом обращении:

```csharp
var chart = fragments.TypeFragment.GetOrCreate<ChartViewModel>();   // создаёт один раз, OnCreated() на первом вызове
fragments.TypeFragment.Require<ChartViewModel>();                   // бросает, если фрагмента ещё нет
fragments.TypeFragment.TryGet<ChartViewModel>(out var existing);    // false вместо исключения
fragments.TypeFragment.Remove<ChartViewModel>();                    // уничтожает; следующее обращение создаст новый
```

```xml
<keel:TypeContent Data="{x:Type vm:ChartViewModel}" />
```

**По ключу** — именованный слот, который заполняет и заменяет любой код; так два места могут показать
два экземпляра одного типа с разными данными:

```csharp
fragments.KeyFragment.CreateFragment<ChartViewModel>("Left", pointsA);   // аргументы уходят в конструктор
fragments.KeyFragment.CreateFragment<ChartViewModel>("Right", pointsB);
fragments.KeyFragment.SetFragment("Right", otherInstance);              // заменяет, предыдущий уничтожается
fragments.KeyFragment.Require<ChartViewModel>("Left");                  // типизированное чтение
fragments.KeyFragment.RemoveFragment("Right");
```

```xml
<keel:KeyContent Key="Left" />
<ContentControl Content="{Binding Slots.Fragments[Right]}" />
```

Обе строки делают одно и то же: `Fragments` — наблюдаемый словарь, поэтому слот можно показать
контролом, который держит ключ в разметке, или обычным биндингом, которому нужен сервис на модели.

| Что нужно | Чем делать |
|---|---|
| Часть, которая существует один раз на экран (шапка, сайдбар, «та же сводка в двух местах») | `TypeContent` → `GetOrCreate<T>()` |
| Несколько мест с одним типом и разными данными | `KeyContent` + `CreateFragment<T>(key, …)` |
| Готовый инстанс, собранный вручную или полученный извне | `KeyContent` + `SetFragment(key, instance)` |
| N одинаковых элементов, лента, список | не слоты: `ItemsControl` + коллекция |

`CreateFragment` берёт зависимости конструктора из DI, а лишние аргументы передаёт в конструктор,
поэтому фрагмент, которому нужны данные (`new ChartViewModel(points)`), всё равно создаёт контейнер.

Одна зависимость, два пути: `IFragmentService` отдаёт `TypeFragment` и `KeyFragment`, и оба ведут к
одному scoped-объекту, поэтому фрагмент, созданный одним путём, виден другому. Там же владение
экземплярами — единственный интерфейс с `Dispose` (`IFragmentStore`) вью-модели не выдаётся.

Контролы берут сервис из собственного data context, который наследуется от экрана, поэтому фрагмент
принадлежит экрану, который его показывает, и умирает вместе с ним. Замена слота или его очистка
поднимает `INotifyCollectionChanged` (и `PropertyChanged` для `Item[]`), поэтому и контрол, и биндинг
выше обновляются сразу.

Один инстанс живёт в одном месте: если положить один объект и в типовой кэш, и в слот — или в два
слота, — бросается `InvalidOperationException`, иначе `Dispose` уничтожил бы его дважды.

`IFragmentSlots.Fragments` — хранилище слотов: read-only вид того же объекта, который меняют методы;
`IFragmentStore.Instances` — плоская коллекция живых фрагментов обоих хранилищ в порядке создания.

## Мессенджер

```csharp
messenger.Subscribe<OrderUpdated>(OnOrderUpdated);   // слабая ссылка на `this`
messenger.Publish(new OrderUpdated(order));          // обработчики в вызывающем потоке
messenger.Unsubscribe<OrderUpdated>(OnOrderUpdated);
```

`Publish` работает по снимку списка подписчиков (подписаться или отписаться внутри обработчика
безопасно), вызывает все обработчики даже если один из них бросил исключение, а затем перебрасывает
собранные исключения одним `AggregateException`. Подписки держат цель слабо — забытый `Unsubscribe` не
течёт, мёртвые записи вычищаются при следующей публикации. Захватывающие лямбды отклоняются с
`ArgumentException`: такой делегат был бы собран сборщиком мусора сразу же.

## Жизненный цикл

| Колбэк | `ViewModel` (экраны) | `Fragment` (кэш) |
|---|---|---|
| `OnCreated` | после того как `NavigateTo` создал экран | на первом `GetOrCreate`/`CreateFragment`/`SetFragment` |
| `OnPause` | когда сверху положили другой экран | вместе с экраном: сервис паузит все живые фрагменты |
| `OnResume` | когда `Back()` вернулся на экран | вместе с экраном |
| `OnDestroy` | после ухода экрана из стека | по `Remove<T>()`/`RemoveFragment` или при диспоузе scope |

## Потоки

Фреймворк ничего не опрашивает и не блокирует. `SetProperty` поднимает событие в вызывающем потоке;
WPF и Avalonia сами маршалят обновления скалярных привязок в диспетчер, поэтому фоновый цикл может
менять привязанное свойство. А вот `ObservableCollection` и другие коллекции по-прежнему нужно менять
в UI-потоке. Долгая работа — это `AsyncRelayCommand` или `async`-метод с `await Task.Delay` /
`await` ввода-вывода; никогда `Task.Wait()` и `Task.Delay(...).Wait()` — они блокируют поток пула.

## Внедрение зависимостей

Точка сборки — `Microsoft.Extensions.DependencyInjection`:

* `ConfigureServices(IServiceCollection)` — ваши регистрации; выполняются до сборки провайдера.
* Сервисы фреймворка добавляются через `TryAdd…`, поэтому ваши реализации побеждают.
* Время жизни: `INavigationService` — singleton, `IFragmentService` (один инстанс на
  `TypeFragment`, `KeyFragment` и `IFragmentStore`) и `IMessengerService` — scoped, один на scope
  экрана, реализации `IFragment` — transient, `IViewModel` — scoped, `IWindowViewModel` — singleton.
* Фрагменты регистрируются через фабрику, поэтому фрагмент с аргументами конструктора не ломает
  валидацию контейнера; такие аргументы передаются в `CreateFragment`.
* Сканирование сборок явное: `AddKeel(typeof(App).Assembly)` либо, по умолчанию, стартовая сборка плюс
  всё, что уже загружено. `ForceLoadAssemblies()` нужен перед стартом только если ваши модели лежат в
  сборке, которую пока никто не загрузил.
* `AppContainer` — обычный `IServiceProvider`: `GetRequiredService<T>()`, `CreateScope()`, никакого
  специфичного API контейнера учить не нужно.
* Провайдер собирается с `ValidateOnBuild`: отсутствующая зависимость падает при старте, а не при первой
  навигации.

## Примеры

Два приложения собирают одни и те же экраны на обеих платформах:

* `src/Example/WpfApp` — WPF: навигация, экран с типовым фрагментом и двумя ключевыми слотами;
* `src/Example/AvaloniaApp` — то же самое на Avalonia.

## Сборка и тесты

```bash
dotnet build
dotnet test tests/Keel.Tests/Keel.Tests.csproj
```

```bash
dotnet test tests/Keel.Avalonia.Tests/Keel.Avalonia.Tests.csproj   # headless Avalonia, любая ОС
```

Тесты ядра идут на любой ОС. WPF-проекты собираются на Linux/macOS благодаря `EnableWindowsTargeting`
(уже включён в `Directory.Build.props`); для запуска примеров WPF и Avalonia нужен десктоп-сеанс.

## Лицензия

MIT — см. [LICENSE](LICENSE).
