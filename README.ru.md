# Keel

[English](README.md) · **Русский**

📚 [Documentation](http://192.168.31.136:3000/rustam/Keel/wiki/Home) · [Документация](http://192.168.31.136:3000/rustam/Keel/wiki/RU-index)

Keel — небольшой MVVM-фреймворк для WPF и Avalonia: экраны со стеком навигации, фрагменты
(переиспользуемые части, которые живут в scope экрана, который их показывает), канал глобальных
событий, уведомления об изменениях и команды. Он нужен приложениям, где экранов и переиспользуемых
частей много, а тащить Prism или ReactiveUI — больше фреймворка, чем нужно для задачи.

Набор зависимостей у каждого пакета — только `Microsoft.Extensions.DependencyInjection`, и ничего не
работает за спиной: ни мониторинга, ни таймеров, ни рефлексии по геттерам. `[Observable]` и
`[Command]` реализованы генератором исходников, который едет внутри пакета и работает на
компиляции: включать при старте нечего, в рантайме платить не за что.

## Зачем это нужно

MVVM работает на обеих платформах из коробки, но каждое приложение пишет одну и ту же обвязку руками:
`INotifyPropertyChanged` в каждой модели, `DataTemplate` на каждую вьюху в `App.xaml`, обёртки
`ICommand`, жонглирование `ContentControl`, чтобы поставить часть внутрь экрана, ручные scope'ы
сервисов и подписки на события, из-за которых мёртвые модели остаются живыми. Keel убирает обвязку и
оставляет остальное: вы пишете модели и вьюхи, а разметка их компонует.

| Задача | Обычные WPF / Avalonia | Keel |
|---|---|---|
| Сообщить об изменении | поле, свойство и вызов `SetProperty` — около 8 строк на свойство | `[Observable]` над `partial`-свойством |
| Связать модель с её вьюхой | блок `DataTemplate` в `App.xaml` на каждую вьюху | `[View(typeof(HomeView))]` на классе |
| Команда | поле `ICommand`, `CanExecute`, ручные вызовы `RaiseCanExecuteChanged()` | `[Command]` на методе |
| Вычисляемое свойство | подъём уведомления в каждом сеттере, который на него влияет, и ручной подъём для вложенного объекта | `[DependsOn(nameof(Source))]` один раз, на вычисляемом члене; источник, реализующий `INotifyPropertyChanged`, тоже отслеживается |
| Состояние операции | `IsBusy` и `Error` вручную в каждом асинхронном методе | `BusyState.RunAsync`, текст ошибки — из `KeelRuntime`, а приёмник `onError` заменяет `catch` ради лога |
| Часть внутри экрана | `ContentControl`, свойство, шаблон, ручная замена и уведомление | `<keel:KeyContent Key="Left" />` или `<keel:TypeContent … />` |
| Зависимости экрана | `new` везде, статический локатор или scope, которым управляют вручную | один DI-scope на экран, зависимости внедряются |
| Освобождение экрана | ручная цепочка `Dispose`, scoped-сервисы, которые живут дольше экрана | scope умирает вместе с экраном, вместе с фрагментами |
| Связь части с экраном | прямая ссылка на родителя или событие, которое течёт | глобальные события со слабыми подписками |
| Возврат назад и пауза | стек, написанный руками; таймеры продолжают идти под накрытым экраном | стек с `Back()`, `saveHistory`, пауза доходит до каждой части |

Откуда берётся выигрыш, по пунктам: свойство — это поле, свойство с вызовом `SetProperty` и подъём
`PropertyChanged`, от четырёх до восьми строк, на Keel — одна строка. Команда — поле с `CanExecute` и
вызовы, которые его пересчитывают, либо один атрибут на методе. Вьюха — блок `DataTemplate` в
`App.xaml`, либо один атрибут на классе. Выигрыш считается на каждый член, поэтому растёт вместе с
числом экранов, частей и команд в приложении.

### Экран: до и после

```csharp
// без Keel
public sealed class HomeViewModel : INotifyPropertyChanged
{
    private int _count;
    public event PropertyChangedEventHandler? PropertyChanged;
    public int Count
    {
        get => _count;
        set
        {
            _count = value;
            PropertyChanged?.Invoke(this, new(nameof(Count)));
        }
    }
    public ICommand StartCommand { get; }
    public HomeViewModel() => StartCommand = new RelayCommand(() => Count++);
}
```

```xml
<!-- без Keel: шаблон на каждую вьюху, написанный руками -->
<DataTemplate DataType="{x:Type vm:HomeViewModel}">
    <views:HomeView />
</DataTemplate>
```

```csharp
// на Keel
[View(typeof(HomeView))]
public partial class HomeViewModel : ViewModel
{
    [Observable]
    public partial int Count { get; set; }

    [Command]
    private void Start() => Count++;
}
```

Чем Keel не является: ни модулей с регионами, ни собственного контейнера, ни фреймворка валидации, ни
навигации по URL, ни скрытых соглашений. Вы регистрируете сервисы, пишете модели, компонуете вьюхи в
разметке.

## Пакеты

Пакета два. Отдельного пакета с ядром нет: сборка `Keel` и её генератор лежат внутри обоих.

| Пакет | Целевая платформа | Что внутри |
|---|---|---|
| `Keel.Wpf` | `net10.0-windows` | всё ядро — абстракции, `BindableBase`, базовые классы моделей, навигация, фрагменты, глобальные события, команды — и генератор `[Observable]`/`[Command]`, WPF-приложение `ConfigurableApplication`, связывание View и ViewModel, контролы `TypeContent` и `KeyContent`, генератор `[DependencyProperty]`/`[AttachedProperty]` |
| `Keel.Avalonia` | `net10.0` | не зависящее от платформы ядро с обоими генераторами, Avalonia-приложение `ConfigurableApplication`, связывание View и ViewModel, `TypeContent` и `KeyContent`, генератор `[StyledProperty]`/`[DirectProperty]`/`[AttachedProperty]` |

Единственная зависимость обоих пакетов — `Microsoft.Extensions.DependencyInjection`. У `Keel.Avalonia`
дополнительно `Avalonia`, у WPF-пакета — framework reference `Microsoft.WindowsDesktop.App.WPF`.

### Что откуда берётся

Оба генератора кладутся в `analyzers/dotnet/cs`, поэтому одного `PackageReference` хватает на всё.

| Что | Внутри пакета | Зачем |
|---|---|---|
| `ViewModel`, `Fragment`, `BindableBase`, `ValidatableBase`, команды, навигация, messenger | `lib/*/Keel.dll` | логика и состояние, без UI |
| `[Observable]`, `[Command]` | `analyzers/dotnet/cs/Keel.Generators.dll` | свойства и команды на этапе компиляции |
| `ConfigurableApplication`, `TypeContent`, `KeyContent`, конвертеры, behaviors, триггеры | `lib/*/Keel.Wpf.dll` или `Keel.Avalonia.dll` | интеграция с платформой |
| `[DependencyProperty]` / `[StyledProperty]` и остальные | `analyzers/dotnet/cs/Keel.Wpf.Generators.dll` или `Keel.Avalonia.Generators.dll` | свойства контролов на этапе компиляции |

### ViewModel и View

Экран — это пара: **view model** с логикой и **view** с XAML. Связь объявляется на view model, и `[View]`
указывает с неё на view.

```csharp
// HomeViewModel.cs — модель называет свою вьюху
[View(typeof(HomeView))]
public sealed partial class HomeViewModel : ViewModel
{
    [Observable]
    public partial int Count { get; set; }
}
```

```csharp
// HomeView.xaml.cs — вьюха, обычный контрол из того же приложения
public sealed partial class HomeView : UserControl
{
}
```

```xml
<!-- HomeView.xaml — разметка этого контрола -->
<UserControl x:Class="MyApp.Views.HomeView"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
    <TextBlock Text="{Binding Count}" />
</UserControl>
```

Пара — это `HomeViewModel` → `HomeView`: атрибут стоит на модели, вьюха остаётся обычным контролом, руками
ничего не регистрируется. `UseKeelDataTemplates()` превращает каждую такую пару в `DataTemplate`, поэтому
привязка к `HomeViewModel` в любом месте рисует `HomeView`.

## WPF

### Корень приложения

`App.xaml` — корневой элемент берётся из `Keel.Wpf`:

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
        base.OnStartup(e);                            // собирает провайдер сервисов

        this.UseDataTemplatesBuilderByAttributes();   // [View] → DataTemplate

        var services = AppContainer!;
        var window = services.GetRequiredService<MainWindow>();
        window.DataContext = services.GetRequiredService<ShellViewModel>();
        MainWindow = window;
        window.Show();
    }

    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton(_ => new MainWindow());
    }
}
```

`base.OnStartup` собирает `IServiceProvider` из `ConfigureServices` и сервисов фреймворка и сканирует
стартовую сборку на реализации `IViewModel`, `IFragment` и `IWindowViewModel`. Провайдер доступен как
`AppContainer`, найденные типы — как `ViewModels`. `OnExit` освобождает провайдер, и вместе с ним
уничтожаются экраны, оставшиеся в стеке навигации.

### Связывание View с ViewModel

```csharp
[View(typeof(HomeView))]
public sealed class HomeViewModel : ViewModel
{
}
```

`this.UseDataTemplatesBuilderByAttributes()` превращает каждую такую пару в `DataTemplate` в
`Application.Resources`, поэтому контент-контрол рисует вьюху той модели, к которой привязан:

```xml
<ContentControl Content="{Binding Current}" />
```

### Композиция экрана

Контролы лежат в пространстве имён `Keel` сборки `Keel.Wpf`:

```xml
xmlns:keel="clr-namespace:Keel;assembly=Keel.Wpf"
```

Часть, которая существует один раз на экран, и две части одного типа с разными данными:

```xml
<StackPanel>
    <keel:TypeContent Data="{x:Type vm:ChartViewModel}" />
    <keel:KeyContent Key="Left" />
    <keel:KeyContent Key="Right" />
</StackPanel>
```

Каждый контент-контрол берёт сервис фрагментов из собственного data context, который наследуется от
экрана, поэтому фрагмент живёт ровно столько же, сколько экран, который его показывает. Замена слота
сразу перерисовывает контрол.

## Avalonia

### Корень приложения

`App.axaml`:

```xml
<keel:ConfigurableApplication xmlns="https://github.com/avaloniaui"
                              xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                              xmlns:keel="clr-namespace:Keel;assembly=Keel.Avalonia"
                              x:Class="MyApp.App"
                              RequestedThemeVariant="Default">
    <Application.Styles>
        <FluentTheme />
    </Application.Styles>
</keel:ConfigurableApplication>
```

`App.axaml.cs`:

```csharp
public partial class App : Keel.ConfigurableApplication
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();    // собирает провайдер сервисов

        this.UseDataTemplatesBuilderByAttributes();   // [View] → ViewDataTemplate

        var window = new MainWindow
        {
            DataContext = AppContainer!.GetRequiredService<MainWindowViewModel>()
        };

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = window;
        }
    }

    protected override void ConfigureServices(IServiceCollection services)
    {
    }
}
```

Вызывайте `base.OnFrameworkInitializationCompleted` первым: он собирает `IServiceProvider` из
`ConfigureServices` и сервисов фреймворка и сканирует стартовую сборку на реализации `IViewModel`,
`IFragment` и `IWindowViewModel`. Провайдер доступен как `AppContainer`, найденные типы — как
`ViewModels`. Освобождается он на `IControlledApplicationLifetime.Exit`, и вместе с ним уничтожаются
экраны, оставшиеся в стеке навигации.

### Связывание View с ViewModel

```csharp
[View(typeof(HomeView))]
public sealed class HomeViewModel : ViewModel
{
}
```

`this.UseDataTemplatesBuilderByAttributes()` добавляет `ViewDataTemplate` в `Application.DataTemplates`
для каждой такой пары, поэтому контент-контрол рисует вьюху той модели, к которой привязан:

```xml
<ContentControl Content="{Binding Current}" />
```

### Композиция экрана

Контролы лежат в пространстве имён `Keel` сборки `Keel.Avalonia`:

```xml
xmlns:keel="clr-namespace:Keel;assembly=Keel.Avalonia"
```

Часть, которая существует один раз на экран, и две части одного типа с разными данными:

```xml
<StackPanel>
    <keel:TypeContent Data="{x:Type vm:ChartViewModel}" />
    <keel:KeyContent Key="Left" />
    <keel:KeyContent Key="Right" />
</StackPanel>
```

Каждый контент-контрол берёт сервис фрагментов из собственного data context, который наследуется от
экрана, поэтому фрагмент живёт ровно столько же, сколько экран, который его показывает. Замена слота
сразу перерисовывает контрол.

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
private double _progress = default!;

public partial double Progress
{
    get => _progress;
    set => SetProperty(ref _progress, value);
}
```

Уведомление происходит ровно тогда, когда сеттер получил новое значение, и в том потоке, который
вызвал сеттер. Если писать руками — ничего не ломается:

```csharp
private double _progress;

public double Progress
{
    get => _progress;
    set => SetProperty(ref _progress, value);   // для равного значения события нет
}
```

Свойство, вычисляемое из других, задаётся явно:

```csharp
private bool _isRunning;

public bool IsIdle => !IsRunning;

public bool IsRunning
{
    get => _isRunning;
    set => SetProperty(ref _isRunning, value, () => OnPropertyChanged(nameof(IsIdle)));
}
```

Списки, привязанные к UI, держат свои уведомления сами: берите `ObservableCollection<T>` и меняйте её в
том потоке, в котором работает UI. Фреймворк коллекции не оборачивает и не подменяет.

## Команды

Генератор превращает метод без параметров в команду:

```csharp
public partial class TestViewModel : Fragment
{
    [Command]
    private void Start() => Data.IsActive = true;

    [Command(CanExecute = nameof(CanRefresh))]
    private async Task RefreshAsync() => await api.LoadAsync();

    public bool CanRefresh => !IsBusy;
}
```

`Start()` становится `StartCommand` (`RelayCommand`), `RefreshAsync()` — `RefreshCommand`
(`AsyncRelayCommand`). `CanExecute` принимает `bool`-свойство или метод без параметров, возвращающий
`bool`, и пересчитывается, когда модель поднимает для него `PropertyChanged`. Команда создаётся при
первом обращении, поэтому модель с десятью командами ничего не выделяет, пока UI их не попросит.

Без генератора команда — это поле:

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
navigation.NavigateTo<HomeViewModel>();                       // заменяет всю историю
navigation.NavigateTo<DetailsViewModel>(saveHistory: true);   // оставляет текущий экран на паузе
navigation.CanGoBack;
navigation.Back();                                            // уничтожает текущий экран и возвращает предыдущий
```

`Back()` бросает `InvalidOperationException`, если возвращаться некуда. Каждый экран получается из
своего scope, который освобождается вместе с экраном, поэтому scoped-зависимости (`IFragmentService`,
`IMessengerService`, ваши собственные) живут ровно столько же, сколько экран. Фрагменты накрытого
экрана встают на паузу вместе с ним и возобновляются, когда он возвращается.

### Оболочка со своим стеком

`CreateScope()` возвращает независимый стек поверх того же контейнера: своя история, свои scope экранов
и свой кэш. Корневой стек не меняется — это и нужно оболочке с постоянным рейлом и рабочей областью, а
рисует её `NavigationHost`:

```csharp
public partial class ShellViewModel : ViewModel
{
    // Создаётся в OnCreated: только тогда экран уже на стеке и вложенный стек привязан к нему.
    public INavigationService? Workspace { get; private set; }

    public override void OnCreated()
    {
        Workspace = navigation.CreateScope();
        Workspace.NavigateToCached<ChatsViewModel>();
    }

    [Command] private void OpenContacts() => Workspace!.NavigateToCached<ContactsViewModel>();
    [Command] private void OpenSettings() => Workspace!.NavigateToCached<SettingsViewModel>();
}
```

```xml
<Grid ColumnDefinitions="80,360,*">
    <!-- рейл и список остаются здесь, в оболочке -->
    <keel:NavigationHost Grid.Column="2" Service="{Binding Workspace}" />
</Grid>
```

Вложенный стек следует за экраном, который его создал: пауза оболочки ставит на паузу текущий экран
рабочей области и его фрагменты, возобновление — возобновляет, уничтожение оболочки уничтожает весь
вложенный стек вместе с кэшем. `CanGoBack` и `Back()` работают в своём стеке.

### Кэшированные разделы

`NavigateToCached<T>` сохраняет экземпляр: следующий переход к тому же типу возвращает тот же экран с
его черновиком и скроллом, без `OnCreated` — только `OnPause` у уходящего и `OnResume` у входящего.
Переключение A→B→A поэтому ничего не стоит:

```csharp
workspace.NavigateToCached<ChatsViewModel>();    // создан один раз
workspace.NavigateToCached<SettingsViewModel>();
workspace.NavigateToCached<ChatsViewModel>();    // тот же экземпляр, состояние живое

workspace.Cached;                                // экраны в кэше
workspace.RemoveCached<SettingsViewModel>();     // OnDestroy и освобождение scope
workspace.ClearCache();
```

`Back()` из обычного экрана возвращает к кэшированному и возобновляет его; кэшированный экран не
уничтожается ни `Back()`, ни навигацией, сбрасывающей историю. Ключ кэша — тип экрана, поэтому два
экрана одного типа с разными данными — это фрагменты (`KeyFragment`), а не кэш навигации. Параметр
передаётся только при создании; `saveHistory` не применяется.

### Одна цепочка для системного «назад»

У телефона есть кнопка и жест «назад», у мыши — кнопка, у клавиатуры — `BrowserBack`. Все они проходят одну
цепочку через `IBackRouter`: сначала верхний оверлей, затем вложенный стек текущего экрана, затем корневой.
В корень окна или единственного вью ставится один `BackRequestHandler` — он ничего не рисует и не занимает
места:

```xml
<!-- Avalonia: платформа поднимает BackRequested; WPF направляет кнопку мыши и клавишу -->
<views:BackRequestHandler />
```

Если закрывать нечего, платформа делает то, что сделала бы без Keel — закрывает единственный вью или
возвращает предыдущую activity. `INavigationService.TryGoBack()` — тот же шаг без исключения: откройте
вложенный стек первым, если кнопка «назад» рабочей области не должна закрывать всю оболочку.

Навигацию решает экран, а не его часть. Часть поднимает глобальное событие, а экран, который её
показывает, решает, куда идти, — так часть не зависит от экрана, в который её поставили:

```csharp
// во фрагменте: он сообщает, что сделал пользователь, и больше ничего
[Command]
private void Open() => events.Publish(new OrderOpened(orderId));

// в экране, который его хостит: решение, куда идти, живёт здесь
events.Subscribe<OrderOpened>(e => navigation.NavigateTo<OrderViewModel>(saveHistory: true));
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

В WPF часть ставится контролом, пространство имён — сборка `Keel.Wpf`:

```xml
<UserControl xmlns:keel="clr-namespace:Keel;assembly=Keel.Wpf">
    <keel:TypeContent Data="{x:Type vm:ChartViewModel}" />
</UserControl>
```

В Avalonia часть ставится контролом, пространство имён — сборка `Keel.Avalonia`:

```xml
<UserControl xmlns:keel="clr-namespace:Keel;assembly=Keel.Avalonia">
    <keel:TypeContent Data="{x:Type vm:ChartViewModel}" />
</UserControl>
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

Слоты по ключу в разметке WPF:

```xml
<UserControl xmlns:keel="clr-namespace:Keel;assembly=Keel.Wpf">
    <keel:KeyContent Key="Left" />
    <keel:KeyContent Key="Right" />
</UserControl>
```

Слоты по ключу в разметке Avalonia:

```xml
<UserControl xmlns:keel="clr-namespace:Keel;assembly=Keel.Avalonia">
    <keel:KeyContent Key="Left" />
    <keel:KeyContent Key="Right" />
</UserControl>
```

| Что нужно | Чем делать |
|---|---|
| Часть, которая существует один раз на экран (шапка, сайдбар, сводка в двух местах) | `TypeContent` → `GetOrCreate<T>()` |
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
поднимает `INotifyCollectionChanged` (и `PropertyChanged` для `Item[]`), поэтому контрол показывает
новое содержимое сразу.

Один инстанс живёт в одном месте: если положить один объект и в типовой кэш, и в слот — или в два
слота, — бросается `InvalidOperationException`, иначе `Dispose` уничтожил бы его дважды.

`IFragmentSlots.Fragments` — хранилище слотов: read-only вид того же объекта, который меняют методы;
`IFragmentStore.Instances` — плоская коллекция живых фрагментов обоих хранилищ в порядке создания.

### Почему части, а не обычные свойства

Часть, показанную через `TypeContent` или `KeyContent`, создаёт контейнер: она получает зависимости
конструктора и живёт в scope экрана. Свойство пришлось бы заполнять самому экрану, то есть экран решал
бы, как собрать каждую часть и когда её уничтожить, — это и есть та обвязка, которую убирают контролы.
Когда части нужны данные при создании, экран передаёт их в `CreateFragment`, а экземпляр всё равно
собирает контейнер.

## Глобальные события

У всех моделей и фрагментов экрана один канал событий — `IMessengerService`:

```csharp
events.Subscribe<OrderUpdated>(OnOrderUpdated);   // слабая ссылка на `this`
events.Publish(new OrderUpdated(order));          // обработчики в вызывающем потоке
events.Unsubscribe<OrderUpdated>(OnOrderUpdated);
```

Сообщение — обычный класс или запись, его тип и есть тема. `Publish` работает по снимку списка
подписчиков (подписаться или отписаться внутри обработчика безопасно), вызывает все обработчики даже
если один из них бросил исключение, а затем перебрасывает собранные исключения одним
`AggregateException`. Подписки держат цель слабо — забытый `Unsubscribe` не течёт, мёртвые записи
вычищаются при следующей публикации. Захватывающие лямбды отклоняются с `ArgumentException`: такой
делегат был бы собран сборщиком мусора сразу же.

Канал создаётся вместе со scope экрана, поэтому экран и все его части видят одни и те же события, а
вместе с экраном канал умирает.

## Жизненный цикл

| Колбэк | `ViewModel` (экраны) | `Fragment` (кэш) |
|---|---|---|
| `OnCreated` | после того как `NavigateTo` создал экран | на первом `GetOrCreate`/`CreateFragment`/`SetFragment` |
| `OnPause` | когда сверху положили другой экран | вместе с экраном: сервис паузит все живые фрагменты |
| `OnResume` | когда `Back()` вернулся на экран | вместе с экраном |
| `OnDestroy` | после ухода экрана из стека | по `Remove<T>()`/`RemoveFragment` или при диспоузе scope |

## Потоки

Фреймворк ничего не опрашивает и не блокирует. `SetProperty` поднимает событие в вызывающем потоке.
WPF маршалит скалярные обновления привязок в свой диспетчер, Avalonia этого не гарантирует, а коллекции
нужно менять на UI-потоке. Сохраняйте UI-контекст в фоновом цикле или маршальте через `IUiDispatcher`.
Долгая работа — это `AsyncRelayCommand` или `async`-метод с `await Task.Delay` /
`await` ввода-вывода; никогда `Task.Wait()` и `Task.Delay(...).Wait()` — они блокируют поток пула.

## Внедрение зависимостей

Точка сборки — `Microsoft.Extensions.DependencyInjection`:

* `ConfigureServices(IServiceCollection)` — ваши регистрации; выполняются до сборки провайдера.
* Сервисы фреймворка добавляются через `TryAdd…`, поэтому ваши реализации побеждают.
* Время жизни: `INavigationService` — singleton; `IFragmentService` (один инстанс на `TypeFragment`,
  `KeyFragment` и `IFragmentStore`) и `IMessengerService` (канал глобальных событий) — scoped, один на
  scope экрана; реализации `IFragment` — transient; `IViewModel` — scoped; `IWindowViewModel` —
  singleton.
* Фрагменты регистрируются через фабрику, поэтому фрагмент с аргументами конструктора не ломает
  валидацию контейнера; такие аргументы передаются в `CreateFragment`.
* Экраны берутся из регистрации, которую генератор пишет на компиляции — без рефлексии, поэтому обрезка
  и NativeAOT видят все модели:

  ```csharp
  public partial class App : Keel.ConfigurableApplication
  {
      protected override IKeelRegistration? Registration => Keel.Generated.KeelRegistration.Instance;

      protected override Assembly[] PluginAssemblies => [typeof(FeatureModule).Assembly];  // тоже сканируется
  }
  ```

  Без этого переопределения приложение остаётся на сканировании ниже; `ConfigureKeel(options => …)`
  применяет настройки рантайма и ничего не регистрирует.
* Сканирование сборок остаётся для плагинов, которых не видит компилятор: `AddKeel(typeof(App).Assembly)`
  либо, по умолчанию, стартовая сборка плюс загруженные сборки, которые ссылаются на Keel.
  `ForceLoadAssemblies()` нужен перед стартом только если ваши модели лежат в сборке, которую пока никто
  не загрузил.
* `AppContainer` — обычный `IServiceProvider`: `GetRequiredService<T>()`, `CreateScope()`, никакого
  специфичного API контейнера учить не нужно.
* Провайдер собирается с `ValidateOnBuild`: отсутствующая зависимость падает при старте, а не при первой
  навигации.

## Примеры

* `src/Example/WpfApp` — WPF-приложение: shell-окно, экран с одним typed-фрагментом и двумя keyed-слотами,
  команды на фрагменте и галерея фич со всеми behaviors, триггерами, конвертерами, диалогами, окнами,
  результатом навигации и маршрутами messenger. Запуск с `WpfApp.exe --smoke` сразу открывает галерею.
* `src/Example/AvaloniaApp` — галерея для Avalonia: титульный экран, галерея фич; `AvaloniaApp --smoke` открывает её сразу.

Галерея — исполняемая версия [матрицы фич](http://192.168.31.136:3000/rustam/Keel/wiki/RU-feature-matrix).

## Инфраструктура

То, что обычно пишут руками в каждом приложении, с теми же правилами, что и остальной Keel: никаких
скрытых потоков, никаких опросов по таймеру и явный выход из каждого состояния.

| Тип | Какую задачу решает |
|---|---|
| `ObservableRangeCollection<T>` | `AddRange`, `ReplaceAll`, `ApplySort`, `RemoveAll` — один `Reset` на вызов вместо события на элемент |
| `Debouncer` | поле поиска: один запуск после того, как ввод остановился |
| `Throttler` | кнопка обновления: не больше одного запуска за интервал |
| `IUiDispatcher` | единственный шов для UI-потока; WPF и Avalonia регистрируют свою реализацию, тесты получают `ImmediateUiDispatcher` |
| `BusyState` | `IsBusy`, `Error`, `Exception`, `RunAsync` и необязательный приёмник `onError` — вью привязывается к состоянию операции, а строка лога не требует `catch`; текст `Error` берётся из форматтера |
| `KeelRuntime` | `ErrorText` и `UnhandledError`: текст для пользователя и единый приёмник фоновых ошибок |
| `FireAndForget` | `Task` и `Task<T>` без ожидания, исключение наблюдается, а не теряется |
| `IDialogService` + `DialogViewModel<TResult>` | диалог возвращает типизированный результат задачей, вызывающий его ждёт; в `Keel.Wpf`/`Keel.Avalonia` есть `IDialogHost`, который показывает view model в окне и закрывает его по установке результата |
| `DisposableBag` | одно место, где освобождаются все подписки экрана |
| `ValidatableBase` | `INotifyDataErrorInfo` поверх `[Required]`, `[Range]`, `[StringLength]`: сгенерированный сеттер проверяет значение при каждой записи |
| `IMessengerService` | подписки-`IDisposable`, слабые и сильные, фильтры, async-обработчики, request/response, политика ошибок на подписку и опциональный проброс в UI-поток |

```csharp
public BusyState Loading { get; } = new();

private readonly DisposableBag _subscriptions = new();

public override void OnCreated() => _subscriptions.Add(Messenger.Subscribe<Saved>(OnSaved));

[Command]
private Task RefreshAsync() => Loading.RunAsync(LoadAsync);
```

## Навигация с параметрами и результатами

Экран получает то, с чем его открыли, и отвечает нижнему экрану при закрытии — общее состояние и
статические поля для передачи данных не нужны.

```csharp
public partial class OrderScreen : ViewModel, INavigationAware
{
    // Записывается в OnNavigatedTo до OnCreated, поэтому первая загрузка уже знает id.
    public string? OrderId { get; private set; }

    // То, с чем вызвали NavigateToAsync; приведите здесь один раз и держите типизированное свойство.
    public void OnNavigatedTo(object? parameter) => OrderId = (string?)parameter;

    // Что передал экран, закрытый сверху через Back(result); null, если не передал ничего.
    public void OnNavigatedBack(object? result)
    {
    }

    public override Task OnCreatedAsync(CancellationToken cancellationToken) => LoadAsync(cancellationToken);
}
```

```csharp
// Открывает экран с параметром "42" и ждёт, пока выполнится его OnCreatedAsync.
await navigation.NavigateToAsync<OrderScreen>("42", saveHistory: true);

// Экран закрывает себя и передаёт "saved" нижнему экрану — тот получит это в OnNavigatedBack.
await navigation.BackAsync(result: "saved");
```

`OnCreatedAsync`, `OnPauseAsync` и `OnDestroyAsync` ожидаются асинхронными методами навигации, а
`LifetimeToken` отменяется после `OnDestroyAsync` — работа, начатая экраном, останавливается вместе с ним.
`NavigateTo`/`Back` остались синхронными и блокируются на этих хуках; экран, который ждёт UI-работу,
открывается асинхронными методами.

`BackAsync` ничего не возвращает: результат уходит нижнему экрану, а не вызывающему. Полный порядок
хуков, включая откат при исключении в `OnCreatedAsync`, — в вики:
[Навигация и фрагменты](http://192.168.31.136:3000/rustam/Keel/wiki/RU-navigation-fragments).

Оба примера открывают `GreetingDialogViewModel` из `TitleViewModel` через `IDialogService` и привязывают
возвращённую строку — путь диалога проверяется самими примерами, а не только тестами.

## Оверлеи и картинка-в-картинке

Оверлей — это view model поверх содержимого `OverlayHost`, а хост — панель в корне окна или единственного
вью, где окон нет вообще. Одна и та же модель бывает полноэкранным слоем и окошком в углу, а `Update`
переносит её без пересоздания вью:

```csharp
// Слой звонка на весь хост: вырез и ресайз учтены.
await overlays.ShowAsync<CallViewModel, object>(call, new OverlayOptions { Placement = OverlayPlacement.Fill });

// Та же вьюха и тот же DataContext, но уже перетаскиваемое окно в углу поверх остальных оверлеев.
overlays.Update(call, new OverlayOptions
{
    Placement = OverlayPlacement.BottomRight,
    Width = 220,
    Height = 140,
    Draggable = true,
    TopMost = true,
    Modal = false,
});

// Системная кнопка «назад» на Android.
overlays.CloseTop();
```

| Часть | Что делает |
|---|---|
| `OverlayPlacement` | `Fill`, `Center`, `Bottom`, `Left`, `Right` и четыре угла |
| `Inset` | отступ от края для углов, по умолчанию `12` |
| `Draggable` | таскается мышью или пальцем, не выходит за хост и прижимается к ближайшему углу |
| `TopMost` | остаётся выше оверлеев, открытых позже |
| `IgnoreSafeArea` | вырез и системная панель учитываются по умолчанию и игнорируются по запросу |
| `Update` | новые раскладка, размер и флаги для открытого оверлея с сохранением вью |
| `CloseTop` | закрывает верхний в стопке |
| `OverlayHost.Attach` | связывает хост с сервисом, когда приложение строит свой контейнер |

Системная картинка-в-картинке — надстройка над этим: `IPictureInPictureHost` с `IsSupported`, `TryEnter`
и `Exit`. Ядро регистрирует `UnsupportedPictureInPictureHost` (`false` на десктопе), а `Keel.Avalonia.Android`
и `Keel.Avalonia.iOS` заменяют его настоящей реализацией. Угловой оверлей работает везде, поэтому в
приложении один путь, а систему оно спрашивает только когда `IsSupported` истинно.

## Адаптивная раскладка

Одна вьюха, три формы. `ResponsiveContent` выбирает тело по ширине, в которую разложен: компакт — меньше 600,
обычный — от 600 до 1024, широкий — от 1024. Поэтому телефон, узкое окно и полный десктоп делят одну вьюху и
одну модель:

```xml
<views:ResponsiveContent>
    <views:ResponsiveContent.CompactContent>
        <Grid> одна колонка </Grid>
    </views:ResponsiveContent.CompactContent>
    <views:ResponsiveContent.WideContent>
        <Grid> рейл, список и содержимое </Grid>
    </views:ResponsiveContent.WideContent>
</views:ResponsiveContent>
```

Класс без своего тела берёт ближайшее более узкое, поэтому два тела покрывают три класса. Пороги лежат в одном
общем месте, поэтому WPF и Avalonia переключаются на одной ширине; класс виден в свойстве `SizeClass` для
стиля или триггера, а тела меняются на ресайзе и на повороте телефона без дополнительного кода.

## Пакеты

| Пакет | Что даёт |
|---|---|
| `Keel.Wpf` | ядро (view models, фрагменты, навигация, messenger, команды, `[Observable]`, `[Command]`) плюс `ConfigurableApplication`, шаблоны вью, `UiDispatcher`, `DialogHost` и WPF-генератор свойств |
| `Keel.Avalonia` | ядро с обоими генераторами плюс слой Avalonia и генератор свойств Avalonia |
| `Keel.Testing` | тестовый кит для моделей: записывающий UI-диспетчер, dialog host без окна, рекордер навигации, сервис оверлеев без хоста и композиция для теста |

Кит не несёт копию ядра: он собирается против того `Keel.dll`, который лежит внутри `Keel.Wpf` или
`Keel.Avalonia`, поэтому все три пакета выходят одной версией.

```csharp
// Тест модели без оконной системы: диспетчер копит работу, тест её прокачивает.
using var provider = TestServices.Build(services => services.AddScoped<OrderViewModel>());
var dispatcher = provider.GetRequiredService<RecordingUiDispatcher>();

var screen = provider.CreateScope().ServiceProvider.GetRequiredService<OrderViewModel>();
await screen.LoadAsync(CancellationToken.None);
dispatcher.RunPending();
```

Валидация работает через data annotations, отдельный пакет не нужен:

```csharp
public partial class OrderViewModel : ValidatableBase
{
    [Observable]
    [Required]
    [StringLength(20, MinimumLength = 3)]
    public partial string? Number { get; set; }
}

// Number = "ab"; → HasErrors, GetErrors("Number") и ErrorsChanged
```

## Trimming и NativeAOT

Ядро помечено как AOT-совместимое: `[Observable]` и `[Command]` работают на этапе компиляции, слабые
подписки messenger переключаются с `Expression.Compile` на `MethodInfo.CreateDelegate`, когда динамический
код недоступен, а анализ trimming включён в сборку. Чего trimming не видит — это сканирование сборок в
`AddKeel`, поэтому в урезанном приложении view models и фрагменты нужно удерживать от вырезания: это
единственное место, где фреймворк рефлексирует по чужим типам.

## Сборка и тесты

```bash
dotnet build
dotnet test tests/Keel.Tests/Keel.Tests.csproj
```

```bash
dotnet test tests/Keel.Avalonia.Tests/Keel.Avalonia.Tests.csproj   # headless Avalonia, любая ОС
```

```bash
dotnet test tests/Keel.Wpf.Tests/Keel.Wpf.Tests.csproj              # WPF-слой, только Windows
```

```bash
dotnet test tests/Keel.Parity.Tests/Keel.Parity.Tests.csproj        # паритет исходников WPF/Avalonia
dotnet test tests/Keel.Wpf.Generators.Tests/Keel.Wpf.Generators.Tests.csproj
dotnet test tests/Keel.Avalonia.Generators.Tests/Keel.Avalonia.Generators.Tests.csproj
```

```bash
# Читает публичный API обоих платформенных деревьев: тип или член, который есть в одном пакете и нет в
# другом, валит прогон, поэтому «один API на двух платформах» проверяется, а не подразумевается.
dotnet test tests/Keel.ApiParity.Tests/Keel.ApiParity.Tests.csproj
```

У примеров есть детерминированная проверка старта:

```bash
dotnet src/Example/WpfApp/bin/Release/net10.0-windows/WpfApp.dll --smoke
dotnet src/Example/AvaloniaApp/bin/Release/net10.0/AvaloniaApp.dll --smoke
```

Тесты ядра и Avalonia идут на любой ОС. WPF-слою нужен десктопный рантайм Windows, поэтому его тесты
запускаются только на Windows; сами проекты собираются на Linux/macOS благодаря
`EnableWindowsTargeting` (уже включён в `Directory.Build.props`). Для запуска примеров нужен
десктоп-сеанс.

## Релиз

У обоих пакетов одна версия, она лежит в `build/Version.props`:

```bash
scripts/bump.sh patch           # 1.0.0 → 1.0.1, коммит и тег v1.0.1
scripts/bump.sh 1.2.0 --push    # версия явно, коммит, тег и пуш

./scripts/pack.sh               # Linux, macOS, Git Bash
pwsh ./build/pack.ps1           # Windows PowerShell 7; для 5.1: powershell -NoProfile -File ./build/pack.ps1
```

Скрипты упаковки собирают `Keel.Wpf` и `Keel.Avalonia` в `artifacts/` и проверяют содержимое обоих
пакетов: сборку ядра, оба генератора, XML-доки, README и иконку.

Пуш тега `v*` публикует пакеты в NuGet-реестр Forgejo через `scripts/publish.sh` и привязывает их к
репозиторию, поэтому они видны в его вкладке Packages; локальный запуск того же скрипта делает то же
самое, а `--skip-duplicate` делает повторный прогон безопасным.

## Лицензия

MIT — см. [LICENSE](LICENSE).

## Платформенные пакеты

`Keel.Avalonia` и `Keel.Wpf` — единственные пакеты: каждый содержит ядро и добавляет то, чему нужно окно.

| Область | Что есть |
|---------|----------|
| Композиция | `AddKeelAvalonia()` / `AddKeelWpf()` в `ConfigurableApplication.ConfigureServices` |
| Представления | `IViewFactory`: сначала `[View]`, потом соглашение `FooViewModel` → `FooView`, в конце видимая заглушка; `UseKeelDataTemplates()` регистрирует шаблоны |
| Окна | `IWindowService` открывает окно вокруг модели в собственном DI-scope, модально или нет, и гасит scope вместе с окном |
| Диалоги | `DialogService` выполняет диалог в своём scope с lifecycle-хуками; окно даёт платформа (`IDialogHost`) |
| Конвертеры | `InverseBool`, `NullToBool`, `StringEmptyToBool`, `EnumToBool`, `Compare`, `ByteSize`, `BoolToVisibility`, `NullToVisibility` и расширения разметки `{conv:...}` |
| Поведения | `EventToCommand`, `KeyBinding`, `Focus`, `SelectAllOnFocus`, `ScrollToEnd`, `EnterKeyCommand`, `DoubleClickCommand`, `LongPressCommand`, `DropFilesCommand` в обоих пакетах, плюс `PasswordBoxBinding` (WPF) — всё отписывается при выгрузке элемента |
| Триггеры | `When`, `DataTrigger`, `MultiDataTrigger`, `PropertyTrigger`, `EventTrigger`, `ConditionalStyle` в обоих пакетах — только на привязках, без вычисления кода |
| Свойства | `[StyledProperty]`, `[DirectProperty]`, `[AttachedProperty]` для Avalonia; `[DependencyProperty]` и `[AttachedProperty]` для WPF. Свойство, хуки, флаги и значение по умолчанию берутся из partial-члена, генератор едет внутри пакета |

### Одинаковый API в обоих пакетах

Пакеты дают одинаковые типы в одинаковых пространствах имён, поэтому один и тот же C# и XAML работает и там, и там:

* `ConfigurableApplication` с `AppContainer`, `ViewModels`, `ConfigureServices` и `BuildContainer`;
* `Keel.Services.ViewFactory`, `WindowService`, `DialogHost`, `UiDispatcher`, `ViewModelTemplateSelector`;
* `Keel.Views.FallbackView`, `WindowView`, `ViewDataTemplate`;
* `Keel.Extensions.UseKeelDataTemplates()`;
* поведения, триггеры и конвертеры — с одинаковыми именами attached-свойств и аксессоров.

Расхождения намеренные и их немного:

* `AddKeelAvalonia()` / `AddKeelWpf()` — точки входа в DI.
* `[StyledProperty]` и `[DirectProperty]` есть только в Avalonia, `[DependencyProperty]` — только в WPF;
  `[AttachedProperty]` есть в обоих. `BindsTwoWayByDefault` есть только в WPF: в Avalonia режим задаётся на привязке.
* `PasswordBoxBinding` есть только в WPF: в Avalonia `TextBox` привязывается по `Text` с `PasswordChar`.
* `KeyBinding.Gesture` разбирается платформой: `Ctrl+S` работает в обоих, а тип `KeyGesture` — платформенный.

`UseKeelDataTemplates()` рисует все модели, найденные сканированием, в обоих пакетах. Модель, зарегистрированная
в контейнере позже, в Avalonia получит шаблон в момент отрисовки; в WPF для такого места назначьте
`ViewModelTemplateSelector` в `ContentTemplateSelector`, потому что WPF ищет неявный шаблон при показе содержимого.

`tests/Keel.Parity.Tests` сравнивает пакеты и падает, если имя, attached-свойство или аксессор начинают расходиться.
