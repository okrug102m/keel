# Keel

[![build](https://github.com/okrug102m/Keel/actions/workflows/build.yml/badge.svg)](https://github.com/okrug102m/Keel/actions/workflows/build.yml)

**Русский** · [English](README.md)

[Документация](http://192.168.31.136:3000/rustam/Keel/wiki/RU-index) · [Матрица фич](http://192.168.31.136:3000/rustam/Keel/wiki/RU-feature-matrix)

Keel — MVVM-фреймворк для Avalonia. Вы пишете модель экрана и его разметку, а фреймворк берёт на себя
обвязку: уведомления об изменениях, команды, навигацию со стеком, части экрана, шину сообщений, диалоги,
окна и оверлеи.

Всё, что можно посчитать на этапе компиляции, считает генератор: `[Observable]`, `[Command]`, `[DependsOn]`
и `[DesignData]` не используют рефлексию в рантайме. `[View]` разрешается через таблицу, которую пишет
генератор (`IViewTable`); старый рефлексивный `ViewLocator` удалён. Фреймворк ничего не
опрашивает по таймеру, не ищет свойства по имени и не запускает фоновых потоков. Ядро не знает ни одной ОС,
поэтому код экрана один и тот же на десктопе и на телефоне.

`Keel.Avalonia` зависит от `Avalonia`, `Microsoft.Extensions.DependencyInjection` и
`System.Security.Cryptography.ProtectedData`; ядро — только от
`Microsoft.Extensions.DependencyInjection.Abstractions`. Все пакеты самодостаточны: ядро и генераторы
лежат внутри, отдельного пакета с ядром нет.

## Содержание

1. [Установка](#установка)
2. [Первый экран](#первый-экран)
3. [Модель и вьюха](#модель-и-вьюха)
4. [Обычные задачи: без Keel и с Keel](#обычные-задачи-без-keel-и-с-keel)
5. [Уведомления об изменениях](#уведомления-об-изменениях)
6. [Команды](#команды)
7. [Валидация](#валидация)
8. [Коллекции](#коллекции)
9. [Занятость, ошибки и фоновые операции](#занятость-ошибки-и-фоновые-операции)
10. [Навигация](#навигация)
11. [Части экрана](#части-экрана)
12. [Шина сообщений](#шина-сообщений)
13. [Диалоги](#диалоги)
14. [Окна](#окна)
15. [Хранилище и настройки](#хранилище-и-настройки)
16. [Кэш медиа](#кэш-медиа)
17. [Оверлеи](#оверлеи)
18. [Уведомления](#уведомления)
19. [Фоновая сессия](#фоновая-сессия)
21. [Состояние сети](#состояние-сети)
21. [Контролы](#контролы)
22. [Поведения, триггеры, конвертеры](#поведения-триггеры-конвертеры)
23. [Адаптивная раскладка](#адаптивная-раскладка)
24. [Потоки](#потоки)
25. [Внедрение зависимостей](#внедрение-зависимостей)
26. [Настройки на старте](#настройки-на-старте)
27. [Данные для дизайнера](#данные-для-дизайнера)
28. [Тестирование](#тестирование)
29. [Trimming и NativeAOT](#trimming-и-nativeaot)
30. [Android и iOS](#android-и-ios)
31. [Веб](#веб)
32. [Примеры и сборка](#примеры-и-сборка)
33. [Лицензия](#лицензия)

## Установка

| Пакет | Платформа | Что внутри |
|---|---|---|
| `Keel.Avalonia` | `net10.0` | ядро, генераторы `[Observable]`/`[Command]` и `[StyledProperty]`/`[DirectProperty]`/`[AttachedProperty]`, `ConfigurableApplication`, привязка модели к вьюхе, контролы, поведения, триггеры, конвертеры |
| `Keel.Avalonia.Android` | `net10.0-android` | системный picture-in-picture и уведомления Android; зависимость на `Keel.Avalonia` |
| `Keel.Notifications.Android` | `net10.0-android` | богатые уведомления: каналы, раскладка переписки, кнопки, ответ из шторки, прогресс и уведомление на весь экран; зависимость на `Keel.Avalonia.Android` |
| `Keel.Avalonia.iOS` | `net10.0-ios` | системный picture-in-picture и уведомления iOS; зависимость на `Keel.Avalonia` |
| `Keel.Avalonia.Web` | `net10.0-browser` | диалоги оверлеями, возможности браузера, `localStorage`, кнопка «назад» вкладки и Web Notifications; зависимость на `Keel.Avalonia` |

```bash
dotnet add package Keel.Avalonia
dotnet add package Keel.Avalonia.Android   # мобильные порты: только для головы на Android
dotnet add package Keel.Notifications.Android   # богатые уведомления поверх головы Android
dotnet add package Keel.Avalonia.iOS       # или для головы на iOS
dotnet add package Keel.Avalonia.Web       # или для головы на WebAssembly
```

Нужен .NET 10. Мобильные пакеты требуют рабочих нагрузок `android`/`ios`, веб-пакет — `wasm-tools`. Остальные
зависимости подтягиваются сами: `Avalonia` и `Microsoft.Extensions.DependencyInjection`.

## Первый экран

```xml
<!-- App.axaml: тот же корень, только из сборки Keel.Avalonia -->
<keel:ConfigurableApplication xmlns="https://github.com/avaloniaui"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:keel="clr-namespace:Keel;assembly=Keel.Avalonia"
    x:Class="MyApp.App">
    <Application.Styles>
        <FluentTheme />
    </Application.Styles>
</keel:ConfigurableApplication>
```

```csharp
// App.axaml.cs: base.OnFrameworkInitializationCompleted() собирает контейнер
public partial class App : Keel.Hosting.ConfigurableApplication
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();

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

Корень окна — один контрол: экран, оверлеи поверх него, системный «назад» и safe area.

```xml
<Window xmlns:views="clr-namespace:Keel.Views;assembly=Keel.Avalonia">
    <views:ApplicationRoot Content="{Binding Current}" />
</Window>
```

Та же разметка годится для единственной вьюхи на телефоне (см. «Android и iOS»): `ApplicationRoot` не знает,
в чём он лежит.

Дальше оба приложения не различаются: одни и те же модели, разметка отличается только пространством имён
`keel`.

## Модель и вьюха

Модель экрана наследует `ViewModel`, вьюха — обычный `UserControl`. Связь объявляется один раз, атрибутом
на модели:

```csharp
[View(typeof(HomeView))]
public sealed partial class HomeViewModel : ViewModel
{
    [Observable]
    public partial int Count { get; set; }
}
```

```xml
<UserControl x:Class="MyApp.Views.HomeView"
             xmlns:vm="clr-namespace:MyApp.ViewModels"
             x:DataType="vm:HomeViewModel">
    <TextBlock Text="{Binding Count}" />
</UserControl>
```

`x:DataType` — не украшение: Avalonia 12 по умолчанию компилирует привязки, и `{Binding}`, у которого неизвестен
тип, — ошибка сборки (`AVLN2100`). Этот режим и стоит держать: компилятор проверяет привязки, а тримминг их
не выбрасывает; достаточно `x:DataType` на корне вью, а шаблон внутри `ItemsControl.ItemTemplate` так же
называет тип своего элемента. Проект, который почему-то не может назвать тип разметки, возвращается к
рефлексии через `AvaloniaUseCompiledBindingsByDefault=false`.

`UseKeelDataTemplates()` превращает каждую пару в `DataTemplate`, поэтому `HomeViewModel` рисуется
`HomeView` в любом `ContentControl`. Пару даёт таблица, которую генератор регистрации пишет из `[View]` на
этапе компиляции: фабрика сравнивает типы и не читает атрибуты или имена типов в рантайме. Модель без пары
получает заметную заглушку `FallbackView`, а не пустое место.

## Обычные задачи: без Keel и с Keel

### 1. Свойство, которое уведомляет

```csharp
// Без Keel
private int _count;
public int Count
{
    get => _count;
    set
    {
        if (_count == value) return;
        _count = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Count)));
    }
}
```

```csharp
// С Keel: сеттер, поле и сравнение пишет генератор
[Observable]
public partial int Count { get; set; }
```

### 2. Свойство, вычисленное из других

```csharp
// Без Keel: уведомление о зависимом свойстве нужно помнить в каждом сеттере-источнике
private string? _query;
public string? Query
{
    get => _query;
    set
    {
        _query = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Query)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEmpty)));
    }
}

public bool IsEmpty => string.IsNullOrEmpty(Query);
```

```csharp
// С Keel: зависимость объявлена один раз, на зависимом члене
[Observable]
public partial string? Query { get; set; }

[DependsOn(nameof(Query))]
public bool IsEmpty => string.IsNullOrEmpty(Query);
```

`[DependsOn]` срабатывает на любое уведомление источника, в том числе на ручной `OnPropertyChanged` и на
изменение внутри вложенного объекта, который сам реализует `INotifyPropertyChanged`.

### 3. Команда с `CanExecute`

```csharp
// Без Keel: класс команды или обёртка, пересчёт CanExecute и вызовы NotifyCanExecuteChanged
public ICommand SaveCommand { get; }

public MyViewModel()
{
    SaveCommand = new RelayCommand(Save, () => !string.IsNullOrEmpty(Name));
}

private void Save() { ... }
```

```csharp
// С Keel: метод и одна ссылка на предикат
[Command(CanExecute = nameof(CanSave))]
private void Save() { ... }

public bool CanSave => !string.IsNullOrEmpty(Name);
```

`Save()` становится свойством `SaveCommand`, метод, возвращающий `Task`, — `AsyncRelayCommand`. Команда
создаётся при первом обращении, сравнение предиката и пересчёт `CanExecute` тоже на генераторе.

### 4. Экран и его шаблон

```xml
<!-- Без Keel: блок на каждую пару в App.xaml -->
<DataTemplate DataType="{x:Type vm:HomeViewModel}">
    <views:HomeView />
</DataTemplate>
```

```csharp
// С Keel: атрибут на модели
[View(typeof(HomeView))]
public sealed partial class HomeViewModel : ViewModel;
```

### 5. Долгая операция с занятостью и ошибкой

```csharp
// Без Keel: try/catch/finally в каждом асинхронном методе
public async Task LoadAsync(CancellationToken token)
{
    IsBusy = true;
    Error = null;
    try
    {
        Items = await api.LoadAsync(token);
    }
    catch (Exception exception)
    {
        logger.LogWarning(exception, "load failed");
        Error = "Не удалось загрузить список";
    }
    finally
    {
        IsBusy = false;
    }
}
```

```csharp
// С Keel: состояние операции — объект, текст ошибки — один раз на приложение
public BusyState Loading { get; } = new(
  exception => $"Не удалось выполнить: {exception.Message}",
  exception => logger.LogWarning(exception, "операция не удалась"));

[Command]
private Task LoadAsync(CancellationToken token) => Loading.RunAsync(LoadCoreAsync, token);

// Вьюха привязывается к состоянию, а не к трём отдельным свойствам
// <keel:BusyHost State="{Binding Loading}"> <ListView ItemsSource="{Binding Items}" /> </keel:BusyHost>
```

Отмена — не ошибка и в `Error` не попадает. `Exception` сохраняется для лога и для вьюхи, а текст берётся
из форматтера, поэтому локализация остаётся в приложении.

### 6. Список, который загружается

```csharp
// Без Keel: ObservableCollection, Dispatcher и ручной Reset
var items = await api.LoadAsync(token);
await Dispatcher.InvokeAsync(() =>
{
    Items.Clear();
    foreach (var item in items) Items.Add(item);
});
```

```csharp
// С Keel: одна замена содержимого = одно событие Reset
Items.ReplaceAll(await api.LoadAsync(token));
```

```xml
<ListView ItemsSource="{Binding Items}" />
```

### 7. Часть экрана

```csharp
// Без Keel: свойство, ContentControl и шаблон, который надо поддерживать руками
public object? Chart { get; set; }
// ...и в разметке: <ContentControl Content="{Binding Chart}" />
```

```xml
<!-- С Keel: часть создаёт контейнер в scope экрана, вьюха рисуется по шаблону -->
<keel:TypeContent Data="{x:Type vm:ChartViewModel}" />
```

Часть получает зависимости конструктора, живёт ровно столько же, сколько экран, и паузится вместе с ним.

### 8. Связь части с экраном

```csharp
// Без Keel: часть держит ссылку на экран или событие, которое не даёт экрану собраться
public event EventHandler? OrderOpened;
OrderOpened?.Invoke(this, EventArgs.Empty);
```

```csharp
// С Keel: часть публикует событие, экран решает, что делать
// в части:
[Command]
private void Open() => events.Publish(new OrderOpened(orderId));

// в экране, который её показывает:
events.Subscribe<OrderOpened>(message => navigation.NavigateTo<OrderViewModel>(message.Id.ToString(), saveHistory: true));
```

Подписка держит цель слабо и отваливается сама, если экран забыли освободить.

### 9. Диалог с результатом

```csharp
// Без Keel: окно, ShowDialog, событие закрытия и флаг, чтобы не прочитать результат дважды
var window = new GreetingWindow { Owner = this };
window.Closed += (_, _) => { ... };
window.ShowDialog();
```

```csharp
// С Keel: диалог — обычная модель, вызывающий ждёт результат
public partial class GreetingViewModel : DialogViewModel<string>
{
    [Observable]
    public partial string? Name { get; set; }

    [Command]
    private void Accept() => Close(Name ?? string.Empty);

    [Command]
    private void Decline() => Cancel();
}

// в экране:
var name = await dialogs.ShowAsync<GreetingViewModel, string>();
Status = name is null ? "отменено" : $"привет, {name}";
```

### 10. Поле поиска с задержкой

```csharp
// Без Keel: таймер, его отмена и забота о том, в каком потоке сработал колбэк
private Timer? _timer;

partial void OnQueryChanged(string? value)
{
    _timer?.Dispose();
    _timer = new Timer(_ => Status = $"поиск: {value}", null, 300, Timeout.Infinite);
}
```

```csharp
// С Keel: одно поле на всю жизнь модели, действие возвращается в поток, где его запланировали
private readonly Debouncer _search = new();

partial void OnQueryChanged(string? value) =>
  _search.Debounce(TimeSpan.FromMilliseconds(300), () => Status = $"поиск: {value}");
```

### 11. Валидация

```csharp
// Без Keel: INotifyDataErrorInfo, словарь ошибок, вызов Validator, событие ErrorsChanged
```

```csharp
// С Keel: атрибуты DataAnnotations, проверка — в сгенерированном сеттере
public partial class OrderViewModel : ValidatableBase
{
    [Observable]
    [Required]
    [StringLength(20, MinimumLength = 3)]
    public partial string? Number { get; set; }
}
```

```xml
<!-- Вьюха ничего не знает про валидацию: Avalonia показывает ошибки сама -->
<TextBox Text="{Binding Number, UpdateSourceTrigger=PropertyChanged}" />
```

### 12. Подтверждение поверх окна

```csharp
// Без Keel: новое окно ради вопроса, которое ломает поток пользователя
var confirm = new ConfirmWindow();
confirm.ShowDialog();
```

```csharp
// С Keel: слой над содержимым; окон может не быть вовсе
var answer = await overlays.ShowAsync<ConfirmViewModel, bool>(
  new OverlayOptions { Placement = OverlayPlacement.Center, Width = 360 });
```

## Уведомления об изменениях

`BindableBase` поднимает `PropertyChanged` только из `SetProperty` и только когда значение действительно
изменилось (`EqualityComparer<T>.Default`). Свойство пишется одной строкой; генератор добавляет поле и
сеттер:

```csharp
public partial class ProgressViewModel : ViewModel
{
    [Observable]
    public partial double Progress { get; set; }
}
```

Эквивалент без генератора — тоже рабочий путь:

```csharp
private double _progress;

public double Progress
{
    get => _progress;
    set => SetProperty(ref _progress, value);
}
```

Второй способ объявления — поле: `[Observable] private double _progress = 0.5;` создаёт свойство
`Progress` и сохраняет инициализатор.

Реакция на изменение без отдельного свойства:

```csharp
[Observable]
public partial string? Query { get; set; }

partial void OnQueryChanged(string? value) => SearchCommand.NotifyCanExecuteChanged();
```

Несколько зависимых членов у одного источника:

```csharp
[Observable]
[Notifies(nameof(IsEmpty))]
[Notifies(nameof(ClearCommand))]
public partial string? Query { get; set; }

[Observable]
[DependsOn(nameof(Query), nameof(Items))]
public bool IsSearchEmpty => Items.Count == 0 && string.IsNullOrEmpty(Query);
```

`[Notifies]` стоит на источнике, `[DependsOn]` — на зависимом члене. Оба имени проверяются на компиляции,
поэтому опечатка — ошибка сборки, а не тихо неработающая привязка. `[DependsOn]` дополнительно срабатывает
на ручное `OnPropertyChanged` и на изменения вложенного объекта, который сам уведомляет об изменениях.

Коллекция — такой же источник: `[DependsOn(nameof(Items))]` подписывается на `CollectionChanged`
(и на `INotifyPropertyChanged`, если коллекция умеет только его), поэтому `Items.Add` обновляет
`IsEmpty`, а `ReplaceAll` обновляет его один раз, а не дважды.

Подписки подключаются при первой привязке: источники подключаются, когда у объекта появляется первый
подписчик `PropertyChanged`, и то же делает чтение свойства команды. Вьюха, которая привязала только
команду, всё равно следует за её `[DependsOn]`, и `CanExecute` остаётся актуальным без ручных вызовов.

За `ObservableRangeCollection<T>` зависимый член следит на уровень глубже: пока он существует, коллекция
сообщает и об изменении состояния её элементов, поэтому счётчик, сумма или команда, вычисленные по строкам,
следуют за строкой без собственной подписки:

```csharp
public ObservableRangeCollection<ContactRow> Rows { get; } = [];

[DependsOn(nameof(Rows))]
public int SelectedCount => Rows.Count(row => row.IsSelected);

[DependsOn(nameof(Rows))]
private bool HasSelection => Rows.Any(row => row.IsSelected);

[Command(CanExecute = nameof(HasSelection))]
[DependsOn(nameof(Rows))]
private void ClearSelection() { /* ... */ }
```

Наблюдение начинается с первым зависимым членом и прекращается с последним, поэтому коллекция, которую
используют только как источник элементов, ничего не платит. Зависимости — на один уровень: элемент, внутри
которого лежит ещё одна коллекция, не отслеживается. Сам вычисляемый член по-прежнему пересчитывается
целиком, а изменение из фонового потока приходит в этом потоке, как и любое другое уведомление.

Массовое обновление строк даёт по изменению на строку, поэтому цикл по списку заставляет член
пересчитываться на каждой строке — квадратичная стоимость. `Batch()` собирает изменения и поднимает одно на
выходе; состав при этом не откладывается, и вьюха сразу видит добавленные и удалённые строки:

```csharp
using (Rows.Batch())
{
    foreach (var row in Rows)
    {
        row.IsSelected = true;   // одно уведомление на весь цикл
    }
}
```

## Команды

```csharp
public partial class EditorViewModel : ViewModel
{
    [Command]
    private void Save() { ... }                        // SaveCommand, RelayCommand

    [Command(CanExecute = nameof(CanRefresh))]
    private async Task RefreshAsync(CancellationToken token) => await api.LoadAsync(token);
    // RefreshCommand, AsyncRelayCommand; предикат CanRefresh пересчитывается сам

    [Command(WithCancelCommand = true)]
    private async Task ImportAsync(CancellationToken token) => ...;
    // ImportCommand и ImportCancelCommand

    public bool CanRefresh => !Loading.IsBusy;
}
```

Поддерживаются методы без параметров и с одним параметром, плюс необязательный последний
`CancellationToken`. Возврат `void` даёт `RelayCommand`, `Task`, `Task<T>`, `ValueTask`, `ValueTask<T>` —
`AsyncRelayCommand`.

`AsyncRelayCommand` запускает задачу и сразу возвращается, поэтому второй клик не запускает параллельный
прогон. Ошибка уходит в `ExecutionFailed`, а если подписчика нет — в `KeelRuntime.UnhandledError`, поэтому
сбой команды не теряется. Отмена — никуда: это не сбой. Флаги:

| Флаг | Смысл |
|---|---|
| `CanExecute` | имя `bool`-свойства или метода; для команды с параметром — метод с тем же параметром |
| `RequiresValid` | `CanExecute` дополнительно требует, чтобы у модели не было ошибок валидации |
| `AllowConcurrent` | повторный вызов запускает второй прогон вместо игнорирования |
| `RethrowOnTask` | ошибка остаётся в задаче, а не только в `ExecutionFailed` |
| `WithCancelCommand` | рядом появляется `<Имя>CancelCommand` |

`RequiresValid` заменяет ручной предикат и подписку на `ErrorsChanged`: команда сама выключается, пока
форма невалидна, и пересчитывается при каждом изменении ошибок.

Без генератора команда — обычное поле: `new RelayCommand(Save, () => CanSave)`.

Ошибки разметки ловит компилятор: не-`partial` класс, метод с двумя параметрами или неизвестное имя в
`CanExecute` — диагностики `KEEL001`…`KEEL053`.

## Валидация

`ValidatableBase` реализует `INotifyDataErrorInfo` поверх атрибутов `System.ComponentModel.DataAnnotations`.
Сгенерированный сеттер проверяет свойство на каждой записи, поэтому вьюха показывает ошибку сразу:

```csharp
public partial class OrderViewModel : ValidatableBase
{
    [Observable]
    [Required]
    [Range(1, 100)]
    public partial int Quantity { get; set; }

    [Observable]
    [RegularExpression(@"^\d{3}-\d{4}$", ErrorMessage = "Формат: 123-4567")]
    public partial string? Code { get; set; }
}
```

Доступно снаружи: `HasErrors`, `GetErrors("Quantity")`, событие `ErrorsChanged`, `ValidateAllProperties()`
для проверки перед сохранением и `ClearErrors()` после сброса.

План формы — какие члены несут атрибут, как их прочитать и сами экземпляры атрибутов — пишется на компиляции
для каждой `partial`-модели. Поэтому сеттер судит одно значение через `Validator.TryValidateValue` по
сгенерированным атрибутам, а проверка всей формы перед сохранением идёт по плану: поле не стоит рефлексии ни
там, ни там. Тип, которого генератор не видел, сохраняет отражённый план, и оба пути дают одинаковые сообщения
(это сверяет тест). Класс без `partial` или класс, который сам переопределяет `ValidationMembers`, остаётся на
отражённом плане — объявлять ничего не нужно.

### Имя, которое объявляет скринридер

Подпись в разметке и имя для автоматизации — две копии одного текста, и они расходятся. Назовите член один раз:

```csharp
[Observable]
[Accessible("Номер заказа")]
[Required]
public partial string? Number { get; set; }
```

Генератор реализует на модели `IAccessibleNames`, `Field` спрашивает у своего `DataContext`, и строка несёт это
имя; сообщение, которое отдаёт модель, становится подсказкой. Модель без `[Accessible]` откатывается к подписи,
так что существующий экран получает доступность, ничего не объявляя.

### Локализация сообщений

Сообщение переводится так, как это всегда делает `DataAnnotations`: класс ресурсов и `nameof`. IDE подсказывает
имя ресурса, компилятор его проверяет, текст приходит уже переведённым:

```csharp
[Observable]
[Required(
    ErrorMessageResourceType = typeof(AppResources),
    ErrorMessageResourceName = nameof(AppResources.ValidationNameRequired))]
public partial string? Name { get; set; }
```

Пара работает у любого атрибута проверки, включая `[CompareWith]`. Своей локализации в Keel нет: ни ключей,
ни ресурсов, ни строк во фреймворке — тексты и переключение языка остаются в приложении.

Ошибки хранятся текстом, поэтому после смены языка один раз вызовите `ValidateAllProperties()` и форма
перерисуется.

### Пара полей

`[CompareWith]` держит подтверждение в согласии с источником. Атрибут ставится на член, который показывает
ошибку, а сгенерированный сеттер перепроверяет его при каждом изменении второго члена:

```csharp
[Observable]
public partial string? Password { get; set; }

[Observable]
[CompareWith(nameof(Password), ErrorMessage = "Пароли не совпадают")]
public partial string? Confirmation { get; set; }
```

Без сообщения текст по умолчанию называет оба члена: `'Confirmation' must match 'Password'.` Изменение любого
из полей обновляет ошибку и `HasErrors`, поэтому `[Command(RequiresValid = true)]` подхватывает это без кода.
Атрибут проверки живёт на partial-свойстве: на `[Observable]`-поле он никогда не сработает — это `KEEL023`;
неизвестное имя в `[CompareWith]` — `KEEL035`.

## Коллекции

`ObservableRangeCollection<T>` меняет много элементов за раз и поднимает один `Reset` вместо события на
каждый элемент:

```csharp
public ObservableRangeCollection<Order> Orders { get; } = [];

Orders.ReplaceAll(loaded);      // заменило всё: одно событие
Orders.AddRange(more);          // добавило пачку: одно событие
Orders.RemoveAll(order => order.IsExpired);
Orders.ApplySort(comparer);
```

Обновление списка без потери выбора и скролла — `SyncBy`: экземпляры с тем же ключом переиспользуются,
а `Add`/`Remove`/`Move` поднимаются только для изменившихся строк, без `Reset`:

```csharp
// SelectedItem и прокрутка остаются на месте: выбранный экземпляр — тот же объект
Orders.SyncBy(loaded, order => order.Id, (existing, incoming) => existing.CopyFrom(incoming));
```

Коллекции нужно менять в UI-потоке — фреймворк не оборачивает их и не подменяет. Загрузку в модель
приносит `AsyncRelayCommand`, `BusyState.RunAsync` или `IUiDispatcher`; на этом поток и заканчивается.

Лента тоже не держит копию процедуры загрузки:

```csharp
var feed = new PagedSource<Message>((offset, count, token) => api.MessagesAsync(offset, count, token));

await feed.LoadMoreAsync();   // добавляет следующую страницу и убирает строку, которую принесла прошлая
```

`Items` — коллекция, к которой привязана вьюха; `HasMore` становится `false` после страницы короче размера,
а `RefreshAsync` очищает её и загружает первую страницу заново. Два одновременных вызова не запускают два
запроса.

## Занятость, ошибки и фоновые операции

`BusyState` — состояние одной операции, обычно свойство модели:

```csharp
public BusyState Loading { get; } = new(
  exception => $"Не удалось выполнить: {exception.Message}",   // текст для пользователя
  exception => logger.LogWarning(exception, "операция не удалась"));   // место для лога

[Command]
private Task LoadAsync() => Loading.RunAsync(LoadCoreAsync);

[DependsOn(nameof(Loading), nameof(Items))]
public bool IsEmpty => !Loading.IsBusy && Items.Count == 0;
```

| Член | Что даёт |
|---|---|
| `IsBusy` | `true`, пока идёт хотя бы одна операция; вложенные вызовы считаются |
| `Error`, `Exception` | текст из форматтера и сам объект исключения |
| `RunAsync` | запуск, сброс прошлой ошибки, `false` при ошибке или отмене |
| `onError` в конструкторе | лог без `catch` в каждом методе |
| `ClearError()` | сброс ошибки без запуска операции |

Операция, у которой есть результат, — `AsyncState<T>`: то же состояние занятости плюс последнее успешное
значение. Неудачное обновление не стирает данные, а отмена не считается ошибкой.

```csharp
public AsyncState<IReadOnlyList<Order>> Orders { get; } = new();

[Command]
private Task LoadAsync(CancellationToken token) =>
  Orders.RunAsync(async inner => await api.LoadAsync(inner), token);

// Пока идёт обновление, вьюха показывает Orders.Value; при ошибке появляется Orders.Error.
[DependsOn(nameof(Orders))]
public bool IsEmpty => !Orders.HasValue || Orders.Value!.Count == 0;
```

Общий форматтер и единый приёмник фоновых ошибок задаются один раз:

```csharp
// в ConfigureServices
services.ConfigureKeel(options =>
{
    options.ErrorText = exception => localizer["error", exception.Message];
    options.UnhandledError = exception => logger.LogError(exception, "фоновая операция");
});
```

`KeelRuntime.ErrorText` и `KeelRuntime.UnhandledError` — те же настройки напрямую, если приложение собирает
контейнер само.

Задача без ожидания, у которой исключение не теряется:

```csharp
// [Command] Execute возвращает void, поэтому запуск «в фоне» — обычное дело
LoadAsync().FireAndForget();

// свой приёмник для конкретного вызова
LoadAsync().FireAndForget(exception => Status = "не удалось");
```

Отменённая задача не считается ошибкой и не попадает ни в приёмник, ни в `UnhandledError`.

`LatestOperation` — когда важен только последний запуск: поиск, фильтр, переключение вкладки.

```csharp
private readonly LatestOperation _search = new();

partial void OnQueryChanged(string? value) => _search.Run(token => LoadAsync(value, token));
```

Новый вызов отменяет предыдущий; завершение старого прогона не сбрасывает состояние нового и не
считается ошибкой.

## Навигация

```csharp
navigation.NavigateTo<HomeViewModel>();                        // заменить историю
navigation.NavigateTo<DetailsViewModel>(saveHistory: true);    // положить поверх, нижний экран на паузе
navigation.CanGoBack;
navigation.Back();                                             // закрыть верхний, разбудить нижний
navigation.Current;                                            // текущий экран
```

```csharp
// Экрану можно передать параметр и получить результат от экрана, который закрылся поверх него
await navigation.NavigateToAsync<OrderViewModel>(orderId, saveHistory: true);
await navigation.BackAsync(result: "saved");
```

```csharp
public partial class OrderViewModel : ViewModel, INavigationAware
{
    public string? OrderId { get; private set; }

    public void OnNavigatedTo(object? parameter) => OrderId = (string?)parameter;

    public void OnNavigatedFrom() { }

    public void OnNavigatedBack(object? result) => Status = (string?)result;
}
```

Каждый экран создаётся в своём DI-scope, который освобождается вместе с ним, поэтому scoped-зависимости
(`IFragmentService`, `IMessengerService`, свои сервисы) живут ровно столько же, сколько экран. Пауза
экрана паузит и его части, возобновление — возобновляет.

Экран с несохранёнными изменениями может не отпускать: реализуйте `INavigationGuard`, и `Back`,
`NavigateTo` и `NavigateToCached` спросят его до того, как что-то изменять. Отказ оставляет экран
текущим и стек нетронутым.

```csharp
public sealed partial class EditorViewModel : ViewModel, INavigationGuard
{
    public Task<bool> CanLeaveAsync(CancellationToken cancellationToken = default) =>
      dialogs.ConfirmDiscardAsync(cancellationToken);
}
```

Синхронные `NavigateTo` и `Back` не блокируют поток: если все хуки завершаются без приостановки, вызов
закончен к моменту возврата, иначе навигация продолжается сама, а вызов сразу возвращается. Ждите через
`NavigateToAsync` и `BackAsync`, когда важен результат — например, когда guard задаёт вопрос.
`OnCreatedAsync`, `OnPauseAsync` и `OnDestroyAsync` ожидаются, а `LifetimeToken` отменяется после
`OnDestroyAsync` — фоновая работа останавливается вместе с экраном.

### Экран по имени

Ссылка извне, пункт меню или восстановленная сессия называют экран текстом, а не типом:

```csharp
[Route("orders")]
public sealed partial class OrdersViewModel : ViewModel
{
}

var moved = await navigation.NavigateToAsync("orders", parameter, saveHistory: true);
```

Таблицу маршрутов сборки пишет генератор регистрации, и сгенерированная регистрация кладёт её в контейнер
после `AddKeel` — руками регистрировать нечего. Поиск — это `switch` по строковым литералам: ни сканирования
на старте, ни рефлексии. Два экрана на одном маршруте и `[Route]` на типе, который не экран, — ошибки сборки
(`KEEL050`, `KEEL051`). `NavigateToAsync("маршрут")` отвечает `false` на неизвестный маршрут или на отказ
экрана уйти, поэтому переход по ссылке не бросает исключение.

### Свой стек у рабочей области

```csharp
public partial class ShellViewModel : ViewModel
{
    // Создаётся в OnCreated: только тогда экран уже в стеке, и вложенный стек привязан к нему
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
    <!-- рейл и список остаются в оболочке -->
    <keel:NavigationHost Grid.Column="2" Service="{Binding Workspace}" />
</Grid>
```

Вложенный стек живёт по правилам родителя: пауза оболочки паузит текущий раздел и его части,
уничтожение оболочки уничтожает весь вложенный стек вместе с кэшем. `CanGoBack` и `Back()` работают
внутри своего стека.

### Разделы без потери состояния

`NavigateToCached<T>` создаёт экран один раз и при повторном переходе возвращает тот же экземпляр:

```csharp
workspace.NavigateToCached<ChatsViewModel>();     // OnCreated, черновик и скролл живут здесь
workspace.NavigateToCached<SettingsViewModel>();
workspace.NavigateToCached<ChatsViewModel>();     // тот же экземпляр: только OnResume

workspace.Cached;                                 // что сейчас в кэше
workspace.RemoveCached<SettingsViewModel>();      // OnDestroy и освобождение scope
workspace.ClearCache();
```

Кэшированный экран не попадает в историю: `Back()` из обычного экрана возвращает к нему и возобновляет
его. Ключ кэша — тип экрана; два экрана одного типа с разными данными — это части (`KeyContent`), а не кэш.

### Системный «назад»

Кнопка «назад» на телефоне, кнопка мыши и `BrowserBack` идут одной цепочкой `IBackRouter`: верхний оверлей,
затем вложенный стек текущего экрана, затем корневой. Обработчик уже есть внутри `ApplicationRoot`; в
приложении без него достаточно положить в корень окна одну строку:

```xml
<views:BackRequestHandler />
```

Когда закрывать нечего, платформа делает то, что делала бы без фреймворка. `TryGoBack()` — тот же шаг без
исключения.

## Части экрана

Часть — модель многоразового куска экрана. Она живёт в scope экрана и адресуется двумя способами.

**По типу** — один экземпляр на тип на экран:

```csharp
var chart = fragments.TypeFragment.GetOrCreate<ChartViewModel>();
fragments.TypeFragment.TryGet<ChartViewModel>(out var existing);
fragments.TypeFragment.Remove<ChartViewModel>();   // следующий доступ создаст новый
```

```xml
<keel:TypeContent Data="{x:Type vm:ChartViewModel}" />
```

**По ключу** — именованный слот, куда можно положить разные экземпляры одного типа:

```csharp
fragments.KeyFragment.CreateFragment<ChartViewModel>("Left", pointsA);   // аргументы уходят в конструктор
fragments.KeyFragment.CreateFragment<ChartViewModel>("Right", pointsB);
fragments.KeyFragment.SetFragment("Right", another);                     // прошлый уничтожается
fragments.KeyFragment.RemoveFragment("Right");
```

```xml
<keel:KeyContent Key="Left" />
<keel:KeyContent Key="Right" />
```

| Задача | Чем пользоваться |
|---|---|
| Часть в одном экземпляре (заголовок, боковая панель) | `TypeContent` + `GetOrCreate<T>()` |
| Один тип в двух местах с разными данными | `KeyContent` + `CreateFragment<T>(key, …)` |
| Готовый экземпляр из другого места | `KeyContent` + `SetFragment(key, instance)` |
| Список одинаковых элементов | не слоты, а `ItemsControl` и коллекция |

Часть собирает контейнер: зависимости приходят из конструктора, данные — через `CreateFragment`. Контролы
берут сервис из своего `DataContext`, поэтому часть принадлежит экрану, который её показывает. Один
экземпляр не может лежать в двух местах: повторная попытка бросает `InvalidOperationException`, иначе
`OnDestroy` вызвался бы дважды.

## Шина сообщений

`IMessengerService` — один канал на scope экрана. Тип сообщения и есть контракт:

```csharp
// в экране: слабая подписка, фильтр, асинхронный обработчик, запрос
_subscriptions.Add(messenger.Subscribe<OrderUpdated>(OnOrderUpdated));

_subscriptions.Add(messenger.Subscribe<FeatureMessage>(
  OnFiltered,
  new MessageSubscription<FeatureMessage> { Filter = message => message.Value % 2 == 0 }));

_subscriptions.Add(messenger.Subscribe<FeatureMessage>(
  OnMessageAsync,
  new MessageSubscription { Weak = false, DispatchToUi = true }));

_subscriptions.Add(messenger.Respond<LoadRequest, Order>(request => repository.Get(request.Id)));
```

```csharp
messenger.Publish(new OrderUpdated(order));                  // обработчики в вызывающем потоке
await messenger.PublishAsync(new OrderUpdated(order));      // ждёт асинхронных обработчиков
var order = await messenger.RequestAsync<LoadRequest, Order>(new LoadRequest(42));
```

| Настройка | Смысл |
|---|---|
| `Weak` | цель держится слабо; забытая отписка не течёт, мёртвые подписки вычищаются при публикации |
| `Filter` | обработчик получает только подходящие сообщения; в `MessageSubscription<T>` без приведения типа |
| `DispatchToUi` | обработчик выполняется в UI-потоке |
| `Errors` | `Throw` собирает сбои в `AggregateException`, `Ignore` пропускает сбой одного подписчика |

Замыкания в слабой подписке запрещены: такой делегат был бы собран сразу. Подписывайте группу методов
(`OnOrderUpdated`) или выключайте `Weak`. Освобождает подписки `DisposableBag` в `OnDestroy`.

Публикация синхронная и без аллокаций, пока в канале нет асинхронных обработчиков. `Publish` не принимает
такой канал на UI-потоке — ожидание заблокировало бы поток, в котором продолжится обработчик, — и бросает
`InvalidOperationException`; для этого случая есть `PublishAsync`. С фонового потока `Publish` по-прежнему
ждёт асинхронные обработчики, поэтому фоновый вызывающий остаётся синхронным.

`IApplicationMessenger` — второй канал, синглтон: сообщение, которое должно пережить экран (выход из
аккаунта, смена темы, вернувшееся соединение), публикуется здесь и доходит до подписчика другого экрана.
Правила подписки те же.

```csharp
// Экран подписывается на общеприложенческое сообщение.
_subscriptions.Add(_application.Subscribe<SignedOut>(OnSignedOut));

// Любой экран публикует его.
_application.Publish(new SignedOut());
```

Подписку можно объявить атрибутом — тогда её ведёт сам экран:

```csharp
// Генератор подписывает при создании экрана и снимает подписку в OnDestroy.
[MessageHandler]
private void OnOrderUpdated(OrderUpdated message) => ...;

// Общеприложенческий канал и UI-поток — параметрами атрибута.
[MessageHandler(Scope = MessageScope.Application, DispatchToUi = true)]
private Task OnSignedOut(SignedOut message, CancellationToken token) => ...;

// Публикация после успешной команды: при ошибке сообщение не уходит.
[Command]
[Publishes(typeof(OrderSaved))]
private Task SaveAsync(CancellationToken token) => repository.SaveAsync(token);
```

Синхронный обработчик по умолчанию слабый, асинхронный — сильный (его состояние нельзя терять), и оба
освобождаются вместе с экраном. Обработчики работают на экранах, фрагментах, диалогах и окнах — везде,
где объект создаётся контейнером.

## Диалоги

Диалог — модель с типизированным результатом:

```csharp
public partial class GreetingViewModel : DialogViewModel<string>
{
    [Observable]
    public partial string? Name { get; set; }

    [Command]
    private void Accept() => Close(Name ?? string.Empty);

    [Command]
    private void Decline() => Cancel();
}
```

```csharp
// Вызывающий ждёт результат: null — диалог отменили или закрыли крестиком
var name = await dialogs.ShowAsync<GreetingViewModel, string>(cancellationToken);
```

`DialogService` создаёт диалог в отдельном scope, вызывает `OnCreated`/`OnDestroy` и показывает его через
платформенный `IDialogHost`. Окно рисует `DialogHost`; там, где окон нет, диалоги идут через оверлеи —
одна регистрация:

```csharp
services.Replace(ServiceDescriptor.Singleton<IDialogHost, OverlayDialogHost>());
```

### Диалог по имени

Пункт меню, сочетание клавиш или восстановленная сессия называют диалог текстом и получают результат в
`object?`:

```csharp
[Dialog("confirm-discard")]
public partial class ConfirmDiscardViewModel : DialogViewModel<bool>
{
}

var answer = await dialogs.ShowAsync("confirm-discard");   // object?, null — отменили

// Тип, известный только в рантайме, идёт тем же путём
var value = await dialogs.ShowAsync(typeof(GreetingViewModel));
```

Таблицу диалогов генератор пишет рядом с таблицей маршрутов и регистрирует её так же, после `AddKeel`. Два
диалога на одном имени (`KEEL052`) и `[Dialog]` на типе, который не наследует `DialogViewModel<TResult>`
(`KEEL053`), — ошибки сборки: у диалога есть результат, поэтому обычный экран им быть не может. Типизированный
вызов `ShowAsync<TDialog, TResult>` не изменился: оба пути делят scope, хуки жизненного цикла и хост,
различается только то, как вызывающий называет результат.

## Окна

```csharp
// Окно вокруг модели: await завершается, когда пользователь его закрыл
await windows.ShowAsync<AboutViewModel>();

// Окно с параметрами и запоминанием размера и позиции
await windows.ShowAsync<DetailsViewModel>(new WindowOptions
{
    Id = "details",
    Title = "Детали",
    Width = 640,
    Height = 480,
    RememberPlacement = true,
    Placement = WindowPlacement.CenterOwner,
});

// Модальное окно, которое возвращает результат
var answer = await windows.ShowDialogAsync<bool>(new ConfirmViewModel(), new WindowOptions { Modal = true });

// Закрыть окно из кода и посмотреть, что открыто
windows.Close(viewModel, result: true);
windows.OpenWindows;
```

Заголовок можно не передавать: модель, реализующая `IWindowTitle`, называет окно сама. Модель,
созданная вне контейнера, тоже работает: `ShowAsync(viewModel)` передаст ей scope окна и вызовет
`OnCreated`/`OnDestroy`. Непустой `Id` поднимает уже открытое окно вместо второго. `SizeToContent`
трактует `Width`/`Height` как максимум.

Позиции окон хранит `IWindowPlacementStore`; по умолчанию — JSON в каталоге настроек приложения, с
откатом во временный каталог. Сохранение не бросает исключений: при неудаче окно просто откроется там,
где открылось бы без него.

На платформе без окон (телефон) `IsSupported` сообщает `false`, а `ShowAsync`/`ShowDialogAsync` бросают
`NotSupportedException` с подсказкой, чем заменить окно. Ничего не падает внутри Avalonia, и одна и та же
модель работает на десктопе и на телефоне:

```csharp
if (windows.IsSupported)
{
    await windows.ShowAsync<AboutViewModel>();
}
else
{
    await overlays.ShowAsync<AboutViewModel, object>(new OverlayOptions { Modal = true });
}
```

## Хранилище и настройки

Экран редко начинается с пустого места: он читает файл, держит настройку или наполняет кэш. Это закрывают
два порта, а где на самом деле лежат байты, решает голова:

* `IAppStorage` — файлы в трёх корнях, `AppData`, `Cache` и `Temporary`, по относительному ключу:
  `ReadTextAsync`, `WriteTextAsync`, `TryWriteAsync`, `ExistsAsync`, `DeleteAsync` и `ListAsync`;
* `ISettingsStore` — значение любого типа как JSON по ключу: `GetAsync<T>`, `SetAsync<T>` и `RemoveAsync`,
  а рядом со значением лежит версия схемы хранилища.

```csharp
public sealed record Draft(string Text, int Caret);

public partial class EditorViewModel(IAppStorage storage, ISettingsStore settings) : ViewModel
{
    public async Task OpenAsync(CancellationToken cancellationToken)
    {
        // Ключ относительный и может содержать папки; отсутствующий файл — это null, не исключение.
        var text = await storage.ReadTextAsync(AppStorageRoot.AppData, "drafts/one.txt", cancellationToken);

        // Нет документа, документ битый или другой версии — во всех случаях default.
        var draft = await settings.GetAsync<Draft>("editor/draft", cancellationToken);
    }
}
```

Ни один из портов не бросает из-за отсутствующего, недоступного или доступного только на чтение файла:
чтение отвечает `null` (`default` для настройки), удаление — `false`, а запись просто завершается.
`TryWriteAsync` — это способ узнать, что ничего не сохранилось: каталог только на чтение, полный диск и
приватное окно отвечают `false`:

```csharp
if (!await storage.TryWriteAsync(AppStorageRoot.AppData, "drafts/one.txt", text, cancellationToken))
{
    Status = "Черновик не сохранён: каталог только для чтения или диск заполнен.";
}
```

`WriteTextAsync` остаётся и делегирует в `TryWriteAsync`, игнорируя ответ, поэтому приложение, написанное до
`TryWriteAsync`, продолжает собираться и ведёт себя как раньше. Файловая реализация пишет временный файл
рядом с целевым и переименовывает его поверх, поэтому читатель никогда не видит половину документа, а на Unix
файл получает режим `0600`; отказ создания или переименования — это `false` у `TryWriteAsync`. Веб-реализация
держит те же документы в `localStorage`, и заполненная квота или приватное окно там тоже дают `false`,
поэтому настройка, записанная на десктопе, имеет ту же форму на странице.

### Папки приложения

Каждая папка, которую создаёт Keel, начинается с имени приложения, поэтому два приложения на Keel на одной
машине не делят настройки, позиции окон и кэш. Имя задаётся один раз, любой из двух форм запуска:

```csharp
services.AddKeelAvalonia(options => options.ApplicationName = "Knot");

// Когда типы приходят из сгенерированной регистрации:
services.ConfigureKeel(options => options.ApplicationName = "Knot");
```

Имя — это имя папки: непустое, без пробелов по краям, без разделителей пути и без символов
`< > : " / \ | ? *` и управляющих символов. Значение, которое нарушает правило, бросает
`ArgumentException` при заполнении опций: опечатка падает на запуске, а не посреди записи.

Если `ApplicationName` не задано, Keel берёт имя сборки точки входа
(`Assembly.GetEntryAssembly()?.GetName().Name`), а при пустом ответе — `"Keel"`: у тестового хоста,
контейнера или trimmed-сборки одним файлом имени может не быть. Умолчание — именно имя сборки, а не
фиксированное `"Keel"`: приложение, назвавшее свою сборку, получает свои папки без единой строки кода
запуска, а приложение с тем же именем сборки, что у другого, всё равно разводится этой опцией.

| Что | Корень | Путь |
|---|---|---|
| Настройки и секреты | `ApplicationData` | `<каталог приложения>/<имя приложения>/` |
| Позиции окон | `ApplicationData` | `<каталог приложения>/<имя приложения>/window-placements.json` |
| Кэш медиа | `LocalApplicationData` | `<локальные данные приложения>/<имя приложения>/media-cache/` |
| Временные файлы | временный каталог | `<temp>/<имя приложения>/Temporary/` |

Кэш медиа лежит в локальном каталоге, а не в roaming-профиле: профиль копировал бы его при каждом входе, а
байты можно скачать заново. Пустой ответ платформы откатывается во временный каталог, а не в запись рядом
с бинарником.

Стандартные построители принимают имя явно, когда приложение строит путь само:
`FileAppStorage.CreateDefault("Knot")`, `FileMediaBlobStore.CreateDefault("Knot")` и
`JsonWindowPlacementStore.CreateDefault("Knot")`. Конструкторы с явными папками или путём к файлу остаются
как были.

Миграции данных прошлой версии **нет**: файлы, которые уже лежат в `%APPDATA%\Keel` или
`%LOCALAPPDATA%\Keel`, остаются там, новые папки начинаются пустыми, настройки берут значения по умолчанию,
а кэш медиа скачивается заново. Молчаливый перенос пользовательских файлов был бы хуже потерянного кэша.

| | Десктоп | Android | iOS | Веб |
|---|---|---|---|---|
| Папки | каталог приложения, локальный кэш, временные файлы — всё под именем приложения | `FilesDir`, `CacheDir` | песочница приложения | `localStorage`; корень — это префикс ключа |
| `AddKeelAvalonia` / `AddKeelAndroid` | `FileAppStorage`, `FileSettingsStore` | те же поверх папок активити | те же | — |
| `AddKeelWeb` | — | — | — | `WebAppStorage`, `WebSettingsStore` поверх `IWebStorage` |

Приложению с trimming или NativeAOT нужен контекст своих типов, и тогда рефлексия хранилищу не нужна:

```csharp
services.AddSingleton<ISettingsStore>(provider =>
  new FileSettingsStore(provider.GetRequiredService<IAppStorage>(), AppJsonContext.Default));
```

Версия хранилища — это версия формы: поднимите её, когда меняется настройка, и старые документы будут
прочитаны как отсутствующие, а не как наполовину верные. Позиции окон — не настройка этого хранилища: у них
свой `IWindowPlacementStore`, синхронный, потому что окно размещается в момент создания.

### Секреты

Токен сессии, ключ обновления и пароль — не настройки: их держит `ISecureStore` там, где защищает платформа,
и платформенных типов в контракте нет:

```csharp
public sealed partial class SignInViewModel(ISecureStore secrets, IAuthApi api) : ViewModel
{
    public async Task SignInAsync(string login, string password, CancellationToken cancellationToken)
    {
        if (!secrets.IsSupported)
        {
            // Эта голова не умеет защищать значение; держим его в памяти и спросим снова в следующий раз.
            return;
        }

        var token = await api.SignInAsync(login, password, cancellationToken);
        await secrets.SetAsync("session", token, cancellationToken);
    }
}
```

Члены отвечают одинаково на всех платформах: отсутствующее значение — `null`, битые данные и отказ платформы
— тоже `null`, и бросают только отменённый вызов и неверный ключ. Голова без механизма объявляет
`IsSupported = false` и ничего не хранит, поэтому приложение не ломается от отсутствия защищённого
хранилища. `TrySetAsync` сообщает, действительно ли секрет сохранён — голова без механизма, протектор,
ответивший `null`, и платформа, отказавшая в записи, отвечают `false`:

```csharp
var kept = await secrets.TrySetAsync("session", token, cancellationToken);

if (!kept)
{
    // При следующем запуске токена не будет: лучше сказать об этом, чем обещать запомненную сессию.
    Status = "На этом устройстве сессию нельзя запомнить.";
}
```

`SetAsync` остаётся и делегирует в `TrySetAsync`, игнорируя ответ, поэтому хранилище, написанное до
`TrySetAsync`, продолжает работать. Это не системные настройки платформы (`NSUserDefaults`, `Preferences`) и
не универсальное хранилище «ключ-значение»: настройкам место в `ISettingsStore`.

У страницы есть ещё одно условие: `crypto.subtle` существует только в защищённом контексте, поэтому у страницы,
отданной по `http://` с адреса, отличного от `localhost`, WebCrypto нет. `WebCryptoSecretProtector.IsSupported`
спрашивает страницу и до готовности моста отвечает `false`: в небезопасном контексте защищённого хранилища нет,
и `TrySetAsync` сообщает, что значение не сохранено, вместо обещания токена, которого не будет при следующем
запуске.

| Голова | Механизм | Где лежит значение | Ограничение |
|---|---|---|---|
| Windows | DPAPI, `CurrentUser` | файл в `<каталог приложения>/<имя приложения>/secrets` | данные другой учётной записи или машины не читаются |
| macOS | Keychain, generic password | связка ключей входа, по элементу на ключ | заблокированная связка читается как отсутствие |
| Linux | без шифрования | файл в `<каталог приложения>/<имя приложения>/secrets` с режимом `0600` | образ диска, root-шелл или резервная копия домашнего каталога содержат секрет |
| Android | Keystore, AES-GCM | приватный каталог приложения | удалённая пользователем запись Keystore теряет значение |
| iOS | Keychain, generic password | связка ключей | заблокированное устройство читается как отсутствие |
| Веб | WebCrypto, AES-GCM | `localStorage`; неизвлекаемый ключ в IndexedDB | скрипт того же origin владеет ключом; копия хранилища без базы браузера не открывает ничего |

`AddKeelAvalonia`, `AddKeelAndroid`, `AddKeelIos` и `AddKeelWeb` регистрируют хранилище головы. Механизмы,
которые шифруют байты, — это реализации `ISecretProtector` поверх `ProtectedSecretStore`; обе головы на
Keychain реализуют `ISecureStore` напрямую, потому что значение хранит сама система. Голова, которой нужен
другой механизм — `libsecret` на Linux, аппаратный токен, хранилище компании, — регистрирует своё:

```csharp
services.Replace(ServiceDescriptor.Singleton<ISecureStore>(new LibsecretSecureStore()));
```

## Кэш медиа

Байты скачанного медиа — превью, оригинал, анимация — лежат на диске через `IMediaBlobStore`, поэтому после
перезапуска, смены контейнера или вытеснения из кэша в памяти тот же файл не качается заново:

```csharp
public sealed partial class FeedViewModel(IMediaBlobStore blobs, IMediaApi api) : ViewModel
{
    [Command]
    private async Task<Bitmap> LoadAsync(string fileId, CancellationToken token)
    {
        var key = fileId + "|preview";   // вариант — часть ключа

        if (await blobs.GetAsync(key, token) is { } cached)
        {
            return Decode(cached);       // попадание: ни запроса, ни ожидания сети
        }

        var bytes = await api.PreviewAsync(fileId, token);
        await blobs.SetAsync(key, bytes, token);

        return Decode(bytes);
    }
}
```

| Член | Смысл |
|---|---|
| `IsSupported` | хранит ли голова байты вообще; `false` на странице и в голом ядре |
| `GetAsync` | байты ключа или `null`, если записи нет либо её нельзя прочитать |
| `SetAsync` | кладёт байты вместо прежней записи; пустой ключ и пустые байты игнорируются |
| `TryWriteAsync` | кладёт байты и отвечает, сохранились ли они; `false`, если ничего не сохранено |
| `RemoveAsync`, `ClearAsync` | удаляют одну запись или все |
| `GetSizeAsync` | занятые байты; ответ берётся из индекса, файлы не читаются |

Ядро регистрирует `NoopMediaBlobStore`, поэтому порт есть на каждой голове. `AddKeelAvalonia` ставит на
место заглушки `FileMediaBlobStore` синглтоном; другая папка или бюджет задаются через `services.Replace`,
и на десктопе с телефоном работает одна и та же реализация. Регистрацию, которую приложение сделало само,
фреймворк не трогает:

```csharp
services.Replace(ServiceDescriptor.Singleton<IMediaBlobStore>(
    new FileMediaBlobStore(Path.Combine(root, "media"), 64L * 1024 * 1024)));
```

* **Где.** `<локальные данные приложения>/<имя приложения>/media-cache`; `Folder` и `BudgetBytes` показывают выбор.
* **Имена.** Имя файла — SHA-256 ключа: ключ приходит с сервера, и путь из серверной строки не строится.
  Вариант входит в ключ, поэтому `fileId|preview` и `fileId|original` — две записи, и одна не подменяет
  другую.
* **Запись.** Байты пишутся во временный `*.tmp`-файл и переименовываются: читатель видит либо старую
  запись, либо новую, но не половину.
* **Бюджет и вытеснение.** По умолчанию 256 МБ. Сверх бюджета первыми уходят записи, написанные раньше
  всех; чтение запись не двигает, поэтому попадание никогда не пишет на диск.
* **Перезапуск.** Индекс восстанавливается из папки при первом обращении: размеры — из файлов, порядок
  вытеснения — по времени последней записи. Пустые, обрезанные и нечитаемые записи удаляются, а
  `*.tmp`-файл старше часа тоже: свежий принадлежит записи, которая вот-вот переименуется.
* **Одна операция на ключ.** Одновременные чтения и одновременные записи одного ключа делят одну операцию
  с диском: второй вызывающий ждёт ту же задачу. Запись ключа, который уже пишется, отбрасывается: это
  то же самое медиа.
* **Ничего не бросаем.** Отсутствующая, доступная только на чтение или недоступная для записи папка
  означает лишь, что байты скачаются заново. Отмена останавливает ожидание вызывающего, а не общую
  операцию.
* **Что не кэшируется.** Хранится ровно то, что передало приложение. Шифрованные и секретные файлы,
  одноразовые ответы служб и всё, что сервер помечает как приватное, сюда не попадают: выбор за
  приложением, своей политики у кэша нет.

У страницы нет файловой системы: `AddKeelWeb` оставляет в контейнере `NoopMediaBlobStore`, поэтому
`IsSupported` равно `false`, чтение отвечает `null`, а запись — `false`. Это нормальный ответ, а не ошибка:
берите порт обязательной зависимостью и проверяйте флаг, а не спрашивайте контейнер через `GetService`:

```csharp
if (!blobs.IsSupported || !await blobs.TryWriteAsync(key, bytes, token))
{
    // ничего не сохранено: следующий запуск скачает заново
}
```

Кэш, который приложение зарегистрировало до или после `AddKeelWeb` (например, на IndexedDB), остаётся:
голова заменяет только регистрацию самого Keel, но не регистрацию приложения.

## Оверлеи

Оверлей — модель поверх содержимого `OverlayHost`, панели в корне окна или единственной вьюхи. Тот же
экземпляр может быть слоем во весь экран и окошком в углу, и `Update` переносит его без пересоздания вьюхи:

```xml
<keel:OverlayHost>
    <Grid> обычное содержимое приложения </Grid>
</keel:OverlayHost>
```

```csharp
// Слой на весь экран: учитывает resize и «вырез» камеры
await overlays.ShowAsync<CallViewModel, object>(call, new OverlayOptions { Placement = OverlayPlacement.Fill });

// Тот же экземпляр и та же вьюха — как перетаскиваемое окошко в углу
overlays.Update(call, new OverlayOptions
{
    Placement = OverlayPlacement.BottomRight,
    Width = 220,
    Height = 140,
    Draggable = true,
    TopMost = true,
    Modal = false,
});

overlays.CloseTop();   // системная кнопка «назад» на Android
```

Опции можно объявить один раз на модели, а не в каждом вызове:

```csharp
[Overlay(Placement = OverlayPlacement.BottomRight, Width = 220, Height = 140, Draggable = true, Modal = false)]
public sealed partial class CallViewModel : ViewModel;

// Явных опций нет — берутся из атрибута
await overlays.ShowAsync<CallViewModel, object>();
```

Затемнение под модальным оверлеем задаёт приложение: `Backdrop` у корня — кисть слоя, по умолчанию
прозрачная, чтобы библиотека не навязывала цвет:

```xml
<views:ApplicationRoot Content="{Binding Current}" Backdrop="#66000000" />
```

Хозяев может быть несколько: экран со своим `OverlayHost` рисует оверлеи, пока он в дереве, а когда он
уходит, сервис возвращается к корневому хосту, и оверлей, открытый позже, попадает туда.

| Параметр | Смысл |
|---|---|
| `Placement` | `Fill`, `Center`, `Bottom`, `Left`, `Right` и четыре угла |
| `Inset` | отступ от края для углов, по умолчанию 12 |
| `Draggable` | перетаскивание мышью или пальцем с прижатием к ближайшему углу |
| `TopMost` | остаётся выше оверлеев, открытых позже |
| `IgnoreSafeArea` | по умолчанию «вырез» и системные панели учитываются |
| `Modal`, `CloseOnEscape`, `CloseOnClickOutside` | как закрывается и перекрывает ли ввод |
| `Update` | новые параметры открытого оверлея без пересоздания вьюхи |
| `CloseTop` | закрывает верхний оверлей |

Системный picture-in-picture — надстройка: `IPictureInPictureHost` с `IsSupported`, `TryEnter`, `Exit`.
На десктопе зарегистрирована заглушка, которая сообщает `false`; `Keel.Avalonia.Android` и
`Keel.Avalonia.iOS` подменяют её настоящей реализацией. Оверлей в углу работает везде, поэтому код
приложения один, а систему оно спрашивает только при `IsSupported`.

## Уведомления

Системное уведомление — сообщение, которое пользователь видит, когда приложение свёрнуто; открытие
возвращается в приложение вместе с тем, что в него положили:

```csharp
public partial class InboxViewModel : ViewModel
{
    private readonly INotificationService _notifications;

    public InboxViewModel(INotificationService notifications) => _notifications = notifications;

    [Command]
    private async Task NotifyAsync(CancellationToken token)
    {
        if (!await _notifications.RequestPermissionAsync(token))
        {
            return;   // отказ — не ошибка: приложение работает дальше
        }

        await _notifications.ShowAsync(
            new NotificationMessage("chat.42", "Аня", "Ты тут?", Payload: "chat/42"),
            token);
    }
}
```

| Член | Смысл |
|---|---|
| `IsSupported` | есть ли на платформе системные уведомления |
| `RequestPermissionAsync` | спросить разрешение один раз; отказ возвращает `false` |
| `ShowAsync` | показать или заменить уведомление с тем же `Id` |
| `CancelAsync`, `CancelAllAsync` | убрать одно или все |
| `TakeActivation` | нажатие, которое запустило приложение (холодный старт), — один раз |
| `Activated` | нажатие, пока приложение живо |

В ядре и в десктопных пакетах зарегистрирован `NoopNotificationService`: `IsSupported` равно `false`, все
вызовы ничего не делают. Мобильные пакеты подменяют его настоящей реализацией; свою можно зарегистрировать
через `services.Replace(...)` — фреймворк не создаёт уведомлений сам.

Полезная нагрузка — ваша строка, фреймворк её не разбирает. Обычная связка: положить в `Payload` маршрут и
перейти по нему при `TakeActivation` из `OnCreated` экрана или из старта приложения.

### Разрешения

Уведомление — лишь одно из разрешений, и `RequestPermissionAsync` отвечает на вопрос о нём одним `bool`.
Экран, который пользуется микрофоном или камерой, и экран, которому важно отличить «отказали, можно
попросить ещё раз» от «отказали навсегда», спрашивает `IPermissionService`:

```csharp
public partial class CallViewModel : ViewModel
{
    private readonly IPermissionService _permissions;

    public CallViewModel(IPermissionService permissions) => _permissions = permissions;

    [Command]
    private async Task CallAsync(CancellationToken token)
    {
        switch (await _permissions.RequestAsync(Capability.Microphone | Capability.Camera, token))
        {
            case PermissionResult.Granted:
                break;
            case PermissionResult.Denied:
                // диалог можно показать снова: объяснить, зачем звонку микрофон, и спросить ещё раз
                break;
            case PermissionResult.PermanentlyDenied:
                // система больше не спросит: отправить пользователя в настройки приложения
                break;
            case PermissionResult.NotSupported:
                // спрашивать нечего: браузер спросит при вызове getUserMedia, или у платформы нет запроса
                break;
        }
    }
}
```

| Результат | Смысл |
|---|---|
| `Granted` | платформа разрешает сейчас |
| `Denied` | отказали; повторный запрос может показать диалог системы |
| `PermanentlyDenied` | отказали навсегда; меняют только настройки системы |
| `NotSupported` | у платформы нет такого запроса, и этот ответ разрешением не станет |

Запрос нескольких флагов отвечает худшим из ответов — выданный микрофон не искупает отказанную камеру — и
останавливается на `PermanentlyDenied` и `NotSupported`: хуже них уже не будет.

| Платформа | Уведомления | Камера, микрофон | Остальное |
|---|---|---|---|
| Десктоп (`AddKeelAvalonia`) | `Granted` | `Granted` | `Granted`: до использования ничего не спрашивается |
| Android (`AddKeelAndroid`) | runtime-разрешение с Android 13, ниже — `Granted` | runtime-разрешение | `Granted`: runtime-разрешения нет |
| iOS (`AddKeelIos`) | `UNUserNotificationCenter` | AVFoundation | `Granted`: runtime-авторизации нет |
| Веб (`AddKeelWeb`) | Permissions API страницы | `NotSupported`: браузер спрашивает при вызове `getUserMedia` | `Granted` |
| Только ядро | `NotSupported` | `NotSupported` | `NotSupported` |

`Denied` появляется там, где система разрешает второй диалог, — на Android, пока
`ShouldShowRequestPermissionRationale` равно `true`. iOS и страница сообщают любой отказ как
`PermanentlyDenied`: ни та, ни другая дважды не спрашивают.

`INotificationService.RequestPermissionAsync` остаётся: это тот же вопрос только об уведомлениях, одним
`bool`, и уже написанный экран работает как раньше. Разойтись ответы не могут — оба ведут к одной настройке
системы.

**Android.** Объявите разрешения в манифесте и передайте ответ диалога из активити:

```xml
<uses-permission android:name="android.permission.RECORD_AUDIO" />
<uses-permission android:name="android.permission.CAMERA" />
<uses-permission android:name="android.permission.POST_NOTIFICATIONS" />
```

```csharp
public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
{
    base.OnRequestPermissionsResult(requestCode, permissions, grantResults);

    if (_permissions?.HandleResult(requestCode, grantResults) != true)
    {
        _notifications?.OnPermissionResult(grantResults.Length > 0 && grantResults[0] == Permission.Granted);
    }
}
```

`AndroidPermissionService` ждёт `HandleResult`, и каждый порт узнаёт свой код запроса, поэтому один ответ
попадает ровно в один сервис.

**iOS.** В `Info.plist` обязательны `NSMicrophoneUsageDescription` и `NSCameraUsageDescription`: без текста
приложение завершается на первом запросе. Отказ на этой голове — всегда `PermanentlyDenied`.

**Веб.** Уведомления спрашиваются через Permissions API страницы: состояние `denied` — это
`PermanentlyDenied`, потому что браузер покажет диалог снова только после того, как пользователь изменит
настройку сайта. Камера и микрофон — `NotSupported`: диалог появляется во время `getUserMedia`, и его ответ —
это поток или исключение того же вызова.

Разрешение — не объявление: `ICapabilityService` может не объявлять камеру вовсе, а
`RequestAsync(Capability.Camera)` всё равно спросит пользователя, потому что вопрос о железе, а не о контроле
Keel.

### Богатые уведомления на Android

Порт ядра несёт заголовок, текст, полезную нагрузку и флаг тишины — и больше ничего, потому что на каждой
платформе он должен значить одно и то же. Каналы, кнопки, ответ из шторки, аватар, группировка, полоса
прогресса и уведомление на весь экран — модель Android, поэтому они живут в `Keel.Notifications.Android` и
ничего не стоят приложению, которое их не просит:

* порта ядра хватает на «показать сообщение и вернуть пользователя»: сообщение чата, докачанный файл,
  напоминание;
* пакет нужен, когда уведомление — переписка (`MessagingStyle`), когда в нём есть кнопки, по которым нажимают,
  не открывая приложение, поле ответа в шторке, полоса прогресса, группа или уведомление звонка на весь экран.

Пакет регистрируется рядом с головой Android, с тем же экземпляром activity:

```csharp
protected override void ConfigureServices(IServiceCollection services)
{
    services.AddKeelAndroid(MainActivity.Current!);
    services.AddKeelRichNotifications(MainActivity.Current!);
}
```

Регистрация `IRichNotificationService`, сделанная приложением, остаётся в силе — до вызова или после него,
как и у любого порта Keel.

```csharp
public partial class ChatViewModel : ViewModel
{
    private readonly IRichNotificationService _rich;

    public ChatViewModel(IRichNotificationService rich) => _rich = rich;

    [Command]
    private async Task NotifyAsync(CancellationToken token)
    {
        await _rich.ShowAsync(
            new RichNotification(
                "chat.42",
                new RichNotificationChannel("chat", "Чат", "Сообщения команды", RichNotificationImportance.High),
                Title: "Аня",
                Text: "Ты тут?",
                SubText: "2 непрочитанных",
                Person: new RichNotificationPerson("Аня"),
                GroupKey: "chat",
                Actions:
                [
                    new RichNotificationAction("open", "Открыть"),
                    new RichNotificationAction("mute", "Без звука", Payload: "chat/42/mute"),
                ],
                ReplyAction: new RichNotificationReply("chat-reply", "Ответить"),
                OnlyAlertOnce: true,
                TimeoutAfter: TimeSpan.FromMinutes(30),
                Payload: "chat/42"),
            token);
    }
}
```

| Часть модели | Что с ней делает Android |
|---|---|
| `Channel` | одна настройка в настройках системы: создаётся с первым уведомлением и больше не понижается |
| `Person` | включает раскладку `MessagingStyle`: имя над сообщением, аватар рядом |
| `Avatar`, `SubText`, `GroupKey` | большая иконка, третья строка и группа в шторке |
| `Actions` | кнопки; не больше трёх, и ответ занимает одно из мест |
| `ReplyAction` | `RemoteInput` с полем ввода прямо в шторке |
| `FullScreenIntent` | открывает activity поверх заблокированного экрана, как звонок |
| `Progress` | полоса прогресса; `Current` зажимается в `0..Max` |
| `OnlyAlertOnce`, `TimeoutAfter` | обновление без второго звука и уведомление, которое убирает себя само |
| `Payload` | возвращается через `TakeActivation` и `Activated` у `INotificationService` |

Нажатие на уведомление идёт тем же маршрутом, что у простого: intent несёт extras, которые читает
`AndroidNotificationService.HandleIntent`, поэтому навигация приложения пишется один раз на оба порта. Нажатие
на кнопку — тоже путь обратно в приложение, та же активация, — и вдобавок поднимает
`IRichNotificationService.ActionInvoked` с идентификатором действия, его нагрузкой и нагрузкой уведомления.
Кнопка холодного старта тоже не теряется: нажатие сохраняется, и `ActionInvoked` отдаёт его первому
подписчику, а ядро хранит то же нажатие как активацию. Ответ из шторки activity не открывает: он поднимает
`ReplyReceived` с текстом и ключом `RichNotificationReply`.

Android 13 спрашивает `POST_NOTIFICATIONS`, и на этот вопрос уже отвечает
`INotificationService.RequestPermissionAsync` или `IPermissionService.RequestAsync(Capability.Notifications)`.
Уведомлению на весь экран нужен `USE_FULL_SCREEN_INTENT`; на Android 14 система выдаёт его по умолчанию только
приложениям звонков и будильников, поэтому уведомлению другого рода нужен особый доступ приложения
(Настройки → Приложения → Особый доступ → Уведомления на весь экран). Оба разрешения объявляет приложение, а
не пакет:

```xml
<uses-permission android:name="android.permission.POST_NOTIFICATIONS" />
<uses-permission android:name="android.permission.USE_FULL_SCREEN_INTENT" />
```

Ограничения — платформенные и применяются до того, как что-то дойдёт до системы:

* канал создаётся один раз. Android не даёт приложению понизить его важность, а повысить её можно только пока
  пользователь не трогал канал, поэтому новая громкость — обычно новый идентификатор канала;
* кнопок не больше трёх; ответ занимает одно место, поэтому уведомление с ответом показывает две кнопки;
* ответ из шторки доходит, пока жив процесс приложения: его приёмник регистрируется во время работы. Уведомление,
  которое должно пережить перезапуск процесса, предлагает действие с полезной нагрузкой;
* группировка сводит уведомления вместе, но сводку — своё уведомление с тем же `GroupKey` — приложение
  показывает само: пакет её не придумывает.

Нажатие приходит в activity, поэтому пробрасывайте его из `OnCreate` и `OnNewIntent` рядом с нажатием ядра:

```csharp
_rich = services.GetService(typeof(IRichNotificationService)) as AndroidRichNotificationService;
_notifications?.HandleIntent(Intent);   // активация: TakeActivation и Activated
_rich?.HandleIntent(Intent);            // кнопка богатого уведомления: ActionInvoked
```

**Ручная проверка на устройстве.** Шаги в том порядке, в котором функция принималась:

1. Запустить приложение на устройстве с Android 13 или новее и выдать `POST_NOTIFICATIONS` на экране, который
   поднимает уведомление.
2. Показать уведомление с `Person` и `ReplyAction`: оно выглядит перепиской — аватар, имя автора и поле ответа
   в шторке.
3. Открыть Настройки → Приложения → приложение → Уведомления: канал есть в списке со своим именем, описанием и
   важностью. Понизить важность там и показать уведомление снова с важностью из модели: настройка не
   возвращается вниз (`adb shell dumpsys notification --noredact` показывает канал).
4. Нажать на тело уведомления: приложение открывается, нагрузка приходит из `TakeActivation` после холодного
   старта или из `Activated`, пока оно работает.
5. Нажать на кнопку: `ActionInvoked` сообщает её идентификатор и обе нагрузки.
6. Потянуть уведомление вниз, вписать текст в поле ответа и отправить: `ReplyReceived` сообщает текст, activity
   не открывается.
7. Показать уведомление с `FullScreenIntent: true` и заблокировать экран. На Android 14 сначала проверить особый
   доступ из раздела разрешений: без него система покажет обычное уведомление поверх экрана.
8. Показать уведомление с `Progress` и обновить его с `OnlyAlertOnce: true`: полоса двигается без второго звука.
   Показать с `TimeoutAfter` и не трогать: оно исчезает само.
9. `CancelAsync(id)` и `CancelAllAsync()` убирают уведомление; после `adb shell am force-stop` уведомление
   уходит вместе с процессом, и ответ из шторки тоже перестаёт приходить.

### Что умеет приложение

Десктопная сборка открывает ссылку, но не умеет делиться; телефон на Android делится и просит фото.
`ICapabilityService` объявляет этот набор один раз на сборку — десктопная реализация несёт ссылки, буфер обмена и файловый диалог,
— а `ApplicationRoot` его публикует, поэтому вьюха спрашивает о том, что у неё уже есть:

```xml
<Button Content="Поделиться" keel:VisibleWhen.Capability="Share" .../>
```

Часть, которой нужна возможность, никем не объявленная, остаётся скрытой — это лучше кнопки, которая ничего
не делает. Платформенная голова подменяет службу своим набором, а разметка не меняется.

### Поделиться и фото

«Поделиться» передаёт текст, ссылку или файл другому приложению; фото приходит с камеры устройства. Оба порта
не несут платформенных типов, поэтому один и тот же экран работает на всех головах:

```csharp
public partial class NoteViewModel : ViewModel
{
    private readonly IShareService _share;
    private readonly IPhotoService _photo;

    public NoteViewModel(IShareService share, IPhotoService photo)
    {
        _share = share;
        _photo = photo;
    }

    [Command]
    private async Task ShareAsync(CancellationToken token)
    {
        var result = await _share.ShareAsync(
            new ShareRequest(
                Text: "Посмотрите заметку",
                Title: "Заметка",
                Link: new Uri("https://example.test/notes/42")),
            token);

        switch (result)
        {
            case ShareResult.Shared:
                break;
            case ShareResult.Cancelled:
                break;   // пользователь закрыл лист: сообщать нечего
            case ShareResult.Declined:
                // нет получателя, нет защищённого контекста или жеста: показать свой запасной вариант
                break;
        }
    }

    [Command]
    private async Task TakePhotoAsync(CancellationToken token)
    {
        var photo = await _photo.TakePhotoAsync(token);

        if (photo is null)
        {
            return;   // отменили, отказали или камеры нет: сообщать нечего
        }

        var bytes = photo.Bytes;
        var contentType = photo.ContentType;   // image/jpeg на Android, тип выбранного файла в вебе
    }
}
```

| Член | Смысл |
|---|---|
| `IShareService.IsSupported` | есть ли у головы действие «поделиться» |
| `IShareService.ShareAsync` | делится; `Shared`, `Cancelled` или `Declined`, отказ не бросает исключение |
| `IPhotoService.IsSupported` | есть ли у головы камера за портом |
| `IPhotoService.TakePhotoAsync` | снимок с типом содержимого или `null` при отмене и отказе |
| `ShareRequest` | `Text`, `Title`, `Link`, `File`; конструктору нужен хотя бы текст, ссылка или файл |
| `ShareFile` | `Name`, `ContentType`, `Bytes`; платформа копирует байты, папка не отдаётся |
| `PhotoResult` | `Bytes` и `ContentType` |

Элемент появляется ровно там, где голова объявила возможность:

```xml
<Button Content="Поделиться" keel:VisibleWhen.Capability="Share" .../>
<Button Content="Снять фото" keel:VisibleWhen.Capability="TakePhoto" .../>
```

| Голова | `Share` | `TakePhoto` |
|---|:-:|:-:|
| Десктоп (`AddKeelAvalonia`) | — | — |
| Android (`AddKeelAndroid`) | ✓ `ACTION_SEND` | ✓ `ACTION_IMAGE_CAPTURE` |
| iOS (`AddKeelIos`) | — | — |
| Веб (`AddKeelWeb`) | ✓ `navigator.share` в защищённом контексте | ✓ файловое поле с `capture` |

Ядро регистрирует `NoopShareService` и `NoopPhotoService`: `IsSupported` равно `false`, «поделиться» отвечает
`ShareResult.Declined`, снимок — `null`, поэтому десктопная сборка и голова без платформенного пакета
собираются и работают. `AddKeelAndroid` и `AddKeelWeb` ставят свои порты; регистрация приложения, сделанная
до или после вызова, побеждает.

**Android: манифест.** Отданный файл и снимок уходят в другое приложение, поэтому приложение объявляет
`FileProvider`; голова пишет байты в `<cache>/keel/` и сама строит content-URI. Authority по умолчанию —
`{package}.keel.files`:

```xml
<manifest ...>
  <application ...>
    <provider
        android:name="androidx.core.content.FileProvider"
        android:authorities="${applicationId}.keel.files"
        android:exported="false"
        android:grantUriPermissions="true">
      <meta-data
          android:name="android.support.FILE_PROVIDER_PATHS"
          android:resource="@xml/file_paths" />
    </provider>
  </application>

  <!-- Android 11 и новее скрывает камеру от ResolveActivity без этого запроса. -->
  <queries>
    <intent>
      <action android:name="android.media.action.IMAGE_CAPTURE" />
    </intent>
  </queries>

  <uses-feature android:name="android.hardware.camera.any" android:required="false" />
</manifest>
```

Сам `FileProvider` приходит из `Xamarin.AndroidX.Core`: добавьте пакет, если приложение его ещё не
подключает.

`Resources/xml/file_paths.xml`:

```xml
<?xml version="1.0" encoding="utf-8"?>
<paths>
  <cache-path name="keel" path="keel/" />
</paths>
```

XML сопоставляет ту же папку кэша, что использует голова; другая папка означает правку провайдера, XML и
authority вместе. Ответ камеры приходит в активити, поэтому передайте его рядом с ответом разрешений:

```csharp
protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
{
    base.OnActivityResult(requestCode, resultCode, data);

    _photo?.HandleResult(requestCode, resultCode, data);
}
```

`AndroidPhotoService.HandleResult` владеет диапазоном 0x4C00–0x4C3F, `AndroidPermissionService.HandleResult` —
0x4B60–0x4BFF, порт уведомлений — 0x4B4C, поэтому один ответ попадает ровно в один сервис. Нажатие «назад»
отвечает `null`, а `IsSupported` равно `false`, когда на устройстве нет камеры или в манифесте нет запроса.

**Проверка на устройстве.**

1. Соберите и установите приложение: `dotnet build samples/AvaloniaMobile/AvaloniaMobile.csproj -c Release`.
2. Откройте экран с кнопкой «поделиться»: на телефоне она видна, а та же разметка на десктопе её скрывает.
3. Поделитесь текстом, ссылкой и файлом: лист открывается, получатель получает всё три. Android сообщает
   `Shared` сразу после появления листа, потому что надёжного ответа после его закрытия нет. В вебе закрытие
   листа отвечает `Cancelled`.
4. Снимите фото: камера открывается, экран получает байты. Нажмите «назад»: вызов отвечает `null`.
5. Отзовите разрешение камеры в настройках приложения: снимок отказывает и отвечает `null`.

**Веб.** `navigator.share` существует только в защищённом контексте — HTTPS или `localhost` — и только при
кратковременной активации пользователя, поэтому `WebShareService.IsSupported` проверяет контекст и функцию, а
`ShareAsync` отвечает `Declined`, когда жест уже потерян. Фото — это `<input type="file" accept="image/*"
capture>`, созданный страницей: на телефоне открывается камера, на десктопе — файловый диалог, а `cancel`
отвечает `null`.

## Фоновая сессия

Телефон усыпляет процесс без видимого окна, поэтому звонку, синхронизации или отправке очереди сообщений
нужно попросить платформу не делать этого. Контракт — одна фраза: «не спи, пока идёт эта работа», — и о самой
работе он ничего не знает, поэтому один и тот же экран работает на всех головах:

```csharp
public partial class UploadViewModel : ViewModel
{
    private readonly IBackgroundSession _session;

    public UploadViewModel(IBackgroundSession session)
    {
        _session = session;
        _session.Stopped += OnStopped;
    }

    [Command]
    private async Task UploadAsync(CancellationToken token)
    {
        if (!await _session.StartAsync(
              new BackgroundSessionRequest("upload", "Отправляю фото", "Нажмите, чтобы вернуться"), token))
        {
            return;   // отказ — не ошибка: доделайте на переднем плане или спросите позже
        }

        try
        {
            await _queue.FlushAsync(token);
        }
        finally
        {
            await _session.StopAsync(CancellationToken.None);
        }
    }

    private void OnStopped(object? sender, BackgroundSessionStoppedEventArgs e) => OnPropertyChanged(nameof(Notice));

    public override void OnDestroy()
    {
        _session.Stopped -= OnStopped;
        base.OnDestroy();
    }
}
```

| Член | Смысл |
|---|---|
| `IsSupported` | умеет ли платформа держать процесс; `false` делает все вызовы пустыми |
| `IsRunning` | идёт ли сессия сейчас |
| `StartAsync` | попросить сессию; `false`, если платформа этого не умеет или отказала |
| `StopAsync` | завершить сессию; безопасно без запуска |
| `Stopped` | платформа сама завершила идущую сессию — с причиной |

Одной сессии за раз хватает всем платформам, которые поддерживает Keel: у телефона одно постоянное
уведомление foreground-службы. Повторный `StartAsync`, пока сессия идёт, обновляет запрос той же сессии и
сообщает успех; `StopAsync` без запуска ничего не делает. Свой `StopAsync` событие `Stopped` не поднимает —
вызывающий и так знает, — а приходит оно в UI-поток: сообщение платформы из другого потока маршалится через
`IUiDispatcher`, поэтому обработчик может менять вью-модель напрямую. Голова без UI в процессе — например,
служба Android без активности — сохраняет поток платформы через `KeelOptions.RaisePortEventsOnUiThread = false`.

| Голова | `IsSupported` | Что происходит |
|---|:-:|---|
| Десктоп (`AddKeelAvalonia`) | `false` | `NoopBackgroundSession`: видимое окно система не усыпляет |
| Веб (`AddKeelWeb`) | `false` | та же заглушка: вкладка живёт, пока открыта, а service worker — вне Keel |
| Android (`AddKeelAndroid`) | `true` | foreground-служба с постоянным уведомлением низкой важности |
| iOS | `false` | реализации пока нет: остаётся заглушка, background task — кандидат на следующую версию |

В ядре зарегистрирован `NoopBackgroundSession`; голова его подменяет, как и любой другой порт. Приложение со
своей платформой регистрирует свою реализацию: после `AddKeel*` она всегда побеждает, а на Android
foreground-сессия — один из портов, которые голова заменяет, потому что служба построена вокруг активности.

### Android: манифест

Службой владеет фреймворк, но **тип foreground-службы задаёт приложение**: звонку, синхронизации и
воспроизведению нужны разные типы, разные разрешения и разные ограничения системы. Объявите службу и тип
работы в `AndroidManifest.xml`:

```xml
<manifest xmlns:android="http://schemas.android.com/apk/res/android">
  <uses-permission android:name="android.permission.FOREGROUND_SERVICE" />
  <uses-permission android:name="android.permission.FOREGROUND_SERVICE_DATA_SYNC" />
  <uses-permission android:name="android.permission.POST_NOTIFICATIONS" />

  <application>
    <service
        android:name="Keel.Services.Background.KeelBackgroundService"
        android:exported="false"
        android:foregroundServiceType="dataSync" />
  </application>
</manifest>
```

Тип выбирается один раз, то есть сессия — это один вид работы. По умолчанию служба переживает задачу: она
продолжает работать, когда пользователь убирает приложение из недавних. Добавьте `android:stopWithTask="true"`,
чтобы завершать её вместе с задачей, — сессия сообщит об этом как `Interrupted`. Частые типы:

| `foregroundServiceType` | Разрешение | Для чего |
|---|---|---|
| `dataSync` | `FOREGROUND_SERVICE_DATA_SYNC` | отправка, синхронизация, очередь сообщений |
| `mediaPlayback` | `FOREGROUND_SERVICE_MEDIA_PLAYBACK` | звук или видео, которое продолжает играть |
| `phoneCall` | `FOREGROUND_SERVICE_PHONE_CALL` | звонок, который система показывает как звонок |
| `microphone`, `camera` | `FOREGROUND_SERVICE_MICROPHONE`, `FOREGROUND_SERVICE_CAMERA` | запись, продолжающаяся в фоне |
| `location` | `FOREGROUND_SERVICE_LOCATION` | отслеживание с разрешением на геолокацию |
| `connectedDevice` | `FOREGROUND_SERVICE_CONNECTED_DEVICE` | связь с часами, машиной или другим устройством |
| `shortService` | нет | минута работы, которую надо быстро закончить |
| `specialUse` | `FOREGROUND_SERVICE_SPECIAL_USE` | случай вне списка, с объявленным подтипом |

Android 14 и новее требуют тип и разрешение этого типа. Без разрешения приложение получит `PermissionDenied`,
с типом, который система не принимает, — `SystemRestricted`, и ни то, ни другое не является исключением для
вызывающего. Постоянное уведомление показывается через порт уведомлений: фреймворк один раз спрашивает
`POST_NOTIFICATIONS` перед первым запуском, и отказ не останавливает службу — Android держит её с уведомлением,
которого пользователь может не видеть, поэтому приложению, которому сообщение важно, стоит само проверить
ответ `RequestPermissionAsync`.

### Android: что отказывает система

Правила foreground-служб меняются с каждой версией, и ответ «не сейчас» — не ошибка приложения:

* **Android 12 и новее** запрещают запускать foreground-службу из фона без исключения. Запускайте сессию, пока
  приложение видно, или из действия уведомления, точного таймера и другого разрешённого случая; иначе
  `StartAsync` вернёт `false` с `SystemRestricted`.
* **Android 14 и новее** проверяют объявленный тип и разрешение этого типа; без объявления будет
  `PermissionDenied`.
* **Android 15 и новее** ограничивают `dataSync` и `mediaProcessing` шестью часами за сутки; система завершает
  службу, и сессия сообщает `ServiceLimit`.
* Система может завершить службу и сама — нехватка памяти, обновление приложения, убранная задача — тогда
  сессия сообщает `Interrupted`. Если процесс убили мгновенно, не сообщается ничего: состояние живёт в памяти,
  и после перезапуска приложение начинает новую сессию, когда возвращается к работе.

| `BackgroundSessionStopReason` | Что делает приложение |
|---|---|
| `PermissionDenied` | попросить разрешение на уведомления или службу либо доделать на переднем плане |
| `SystemRestricted` | дождаться, пока приложение станет видимым, и попросить снова; это «не сейчас», а не сбой |
| `ServiceLimit` | продолжить новой сессией или доделать на переднем плане до лимита |
| `Interrupted` | возобновить работу при следующем запуске приложения |
| `Unknown` | считать `Interrupted`; в `Message` — текст платформы для журнала |

`StartAsync` возвращает `false`, когда платформа отказалась запускать; если отказ случился в самом вызове, та же
причина приходит через `Stopped` ещё до возврата. Сбой после запуска — нет записи в манифесте, тип, который
система не принимает, — доходит до `Stopped` мгновением позже, и тогда же `IsRunning` становится `false`. Ни
один путь не бросает исключений: платформа без фоновых сессий отвечает `false` и не делает ничего.

### Проверка службы на устройстве

Модульные тесты покрывают автомат состояний и заглушку; саму foreground-службу проверяют на телефоне:

1. Объявите службу с типом работы (см. выше), установите приложение и разрешите `POST_NOTIFICATIONS`, когда
   система спросит.
2. Запустите сессию с видимого экрана: появляется постоянное уведомление, а
   `adb shell dumpsys activity services Keel.Services.Background.KeelBackgroundService` показывает службу на переднем
   плане.
3. Нажмите Home и оставьте приложение на несколько минут: работа продолжается, уведомление остаётся.
4. Остановите сессию: уведомление исчезает, `dumpsys` не показывает службу, а `Stopped` не поднимается.
5. Отзовите разрешение на уведомления в настройках системы (`adb shell pm revoke <package>
   android.permission.POST_NOTIFICATIONS`) и запустите снова: служба всё равно работает, поэтому приложение
   само решает, продолжать ли без видимого уведомления.
6. Запустите сессию из фона — например, через `adb shell am start-foreground-service`, пока приложение не
   видно, — и убедитесь, что `StartAsync` вернул `false`, а `Stopped` принёс `SystemRestricted`, а не
   исключение.

## Состояние сети

Упавший запрос — поздний ответ на вопрос «есть ли сеть», а живой сокет — неверный: Wi-Fi пропал, а соединение
ещё висит. `IConnectivityService` отвечает на вопрос до запроса и сообщает, когда ответ меняется:

```csharp
public partial class OfflineBarViewModel : ViewModel
{
    private readonly IConnectivityService _network;

    public OfflineBarViewModel(IConnectivityService network)
    {
        _network = network;
        _network.ConnectivityChanged += OnConnectivityChanged;
    }

    public bool IsVisible => _network.IsSupported && !_network.IsOnline;

    public override void OnDestroy()
    {
        _network.ConnectivityChanged -= OnConnectivityChanged;
        base.OnDestroy();
    }

    private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e) =>
      OnPropertyChanged(nameof(IsVisible));
}
```

| Член | Значение |
|---|---|
| `IsSupported` | есть ли у платформы вообще понятие сети; при `false` два следующих ничего не значат |
| `IsOnline` | состояние, которое платформа сообщила последним; снимок, а не запрос |
| `ConnectivityChanged` | событие после настоящего изменения, один раз на изменение; в аргументах новое состояние |

Что считается «онлайн», у платформ разное, потому что и измеряют они разное:

| Платформа | «Онлайн», когда |
|---|---|
| десктоп | любой интерфейс поднят и имеет адрес, отличный от loopback — `NetworkInterface.GetIsNetworkAvailable`, изменения через `NetworkChange.NetworkAddressChanged` |
| Android | сеть по умолчанию валидирована, то есть выставлен `NET_CAPABILITY_VALIDATED`: Wi-Fi со страницей входа считается офлайном |
| веб | `navigator.onLine` равен true; подписка — события `online` и `offline` страницы |
| iOS | реализация десктопа: платформа сообщает состояние канала, а событие адреса — когда оно изменилось |

«Онлайн» никогда не значит «сервер доступен»: captive portal, упавший API и заблокированный системой запрос
остаются онлайном. Экран, которому нужен конкретный хост, всё равно смотрит на результат своего запроса; это
состояние говорит лишь о том, имеет ли смысл спрашивать.

Событие приходит из подписки платформы — по таймеру ничего не опрашивается — и попадает в UI-поток: вызов
платформы из другого потока маршалится через `IUiDispatcher`, поэтому обработчик может менять вью-модель
напрямую. Голова без UI в процессе сохраняет поток платформы через
`KeelOptions.RaisePortEventsOnUiThread = false`.

`AddKeelAvalonia` регистрирует реализацию десктопа, `AddKeelWeb` и `AddKeelAndroid` заменяют её своей; общее у
голов — интерфейс, а не класс. Одно ядро регистрирует `NoopConnectivityService`: `IsSupported` = `false`, а
`IsOnline` остаётся `true`, чтобы экран, забывший про флаг, не заблокировал себя. Приложение с более надёжным
источником правды — например, проверкой здоровья своего API — регистрирует свой `IConnectivityService` до или
после `AddKeel*`.

## Контролы

| Контрол | Что делает |
|---|---|
| `ApplicationRoot` | корень приложения: экран, оверлеи, системный «назад», safe area |
| `BusyHost` | индикатор и панель ошибки поверх содержимого по `BusyState` |
| `EmptyState` | заглушка «пусто» с заголовком, описанием и командой |
| `ResponsiveContent` | одно из трёх тел по ширине |
| `TypeContent` | часть экрана по типу |
| `KeyContent` | часть экрана по ключу |
| `NavigationHost` | вложенный стек, подключённый свойством `Service` |
| `BackRequestHandler` | системный «назад» одной цепочкой |
| `OverlayHost` | корень, поверх которого показываются оверлеи |
| `NativeSurface` | нативный вид платформы (видео, карта) или обычное содержимое вместо него |

```xml
<views:ApplicationRoot Content="{Binding Current}" Backdrop="#66000000" />
```

`ApplicationRoot` — единственное место, куда приложение пишет разметку корня; приложение на
`ConfigurableApplication` не пишет больше ничего, а приложение со своим контейнером один раз вызывает
`root.Attach(provider)` и повторяет это после смены контейнера — контрол переподключается, а не пересоздаётся.
`NativeSurface` показывает `Surface` (обычно собственный `NativeControlHost` приложения), а когда его нет —
`Content`: на телефоне видео идёт нативной поверхностью, на десктопе кадрами, и разметка одна.

```xml
<keel:BusyHost State="{Binding Loading}" RetryCommand="{Binding RefreshCommand}">
    <ListView ItemsSource="{Binding Items}" />
</keel:BusyHost>

<keel:EmptyState
    IsActive="{Binding IsEmpty}"
    Title="Пока ничего нет"
    Description="Как только появится первый заказ, он будет здесь."
    Command="{Binding RefreshCommand}"
    CommandContent="Обновить" />
```

`BusyHost` показывает индикатор, пока `IsBusy`, и панель с `Error` при ошибке; `RetryCommand` превращается
в кнопку повтора, а шаблон ошибки (`ErrorTemplate`) получает саму `BusyState`. `EmptyState` не содержит
встроенных текстов и иконок: всё приходит свойствами и шаблоном.

### Строка формы

`Field` — одна строка формы: подпись, редактор и сообщение, которое модель экрана сообщает для этого члена.
Сообщение приходит из `INotifyDataErrorInfo` контекста данных, который `ValidatableBase` уже реализует,
поэтому экран не копирует текст ошибки в собственный `TextBlock`.

```xml
<keel:Field Member="Number" Label="Номер" Required="True">
    <TextBox Text="{Binding Number}"/>
</keel:Field>
```

`Required` помечает подпись; контрол не ходит рефлексией по атрибутам члена, потому что урезанная мобильная
сборка теряет рефлексию первой. Подпись и сообщение несут классы `keel-field-label` и `keel-field-error`,
поэтому внешний вид остаётся в стилях приложения. После неудачной отправки `Field.FocusFirstInvalid(form)`
ставит клавиатуру в первую строку с сообщением и прокручивает её в видимую область.

## Поведения, триггеры, конвертеры

```xml
<!-- Видимость по bool, без конвертера -->
<TextBlock Text="нет соединения" behaviors:VisibleWhen.Value="{Binding IsOffline}" />

<!-- Отправка по Enter и фокус с выделением текста -->
<TextBox behaviors:EnterKeyCommand.Command="{Binding SendCommand}"
         behaviors:FocusWhen.Value="{Binding IsComposerFocused}"
         behaviors:FocusWhen.SelectAll="True" />

<!-- Сочетание клавиш в пределах элемента или окна -->
<Button behaviors:KeyGesture.Key="S"
        behaviors:KeyGesture.Modifiers="Control"
        behaviors:KeyGesture.Command="{Binding SaveCommand}"
        behaviors:KeyGesture.Scope="Window" />

<!-- Лента, которая держится за концом, но не дёргается, пока пользователь читает выше -->
<ScrollViewer behaviors:ScrollToEnd.Value="True"
              behaviors:ScrollToEnd.OnlyWhenAtBottom="True"
              behaviors:ScrollToEnd.Tolerance="48" />

<!-- Выбранный элемент списка прокручивается в центр -->
<ListBox behaviors:ScrollToItem.Value="{Binding SelectedItem}" />

<!-- Стрелки листают горизонтальную ленту; в Avalonia элемент называется #Strip -->
<Button behaviors:HorizontalScroll.Direction="Right"
        behaviors:HorizontalScroll.Target="{Binding ElementName=Strip}" />

<!-- Фокус возвращается в поле на каждый новый запрос -->
<TextBox behaviors:FocusTrigger.Value="{Binding FocusRequest}" />

<!-- «Удерживать для записи»: работа идёт между нажатием и отпусканием -->
<Button behaviors:HoldCommand.Command="{Binding StartRecording}"
        behaviors:HoldCommand.ReleaseCommand="{Binding StopRecording}" />

<!-- Выпадающий список закрывается по нажатию мимо него -->
<Border behaviors:DismissOnClick.Command="{Binding CloseSuggestions}" />

<!-- Файлы из буфера уходят в команду по Ctrl+V (Cmd+V на macOS), когда зона в фокусе -->
<Border Focusable="True" behaviors:PasteFiles.Command="{Binding AddFilesCommand}" />

<!-- Скринридер называет контрол из модели: имя для строки, для поля ввода и для озвучки — одно -->
<Button behaviors:Accessible.Member="Number"
        behaviors:Accessible.Help="Открывает заказ"
        behaviors:Accessible.Required="True" />
```

| Группа | Что есть |
|---|---|
| Поведения | `EventToCommand`, `DoubleClickCommand`, `LongPressCommand`, `EnterKeyCommand`, `DropFilesCommand`, `PasteFiles`, `HoldCommand`, `DismissOnClick`, `ScrollToItem`, `HorizontalScroll`, `FocusTrigger`, `KeyBinding`, `KeyGesture`, `Focus`, `FocusWhen` (+ `SelectAll`), `SelectAllOnFocus`, `ScrollToEnd`, `VisibleWhen`, `CollapsedWhen`, `Accessible` (+ `Name`, `Member`, `Help`, `Required`) |
| Триггеры | `When`, `DataTrigger`, `MultiDataTrigger`, `PropertyTrigger`, `EventTrigger`, `ConditionalStyle` |
| Конвертеры | `InverseBool`, `BoolToVisibility`, `NullToBool`, `NullToVisibility`, `StringEmptyToBool`, `EnumToBool`, `Compare`, `ByteSize`; в XAML — разметкой `{conv:InverseBool}` |
| Свойства контрола | `[StyledProperty]`, `[DirectProperty]`, `[AttachedProperty]` — по `partial`-члену; `Host` у attached выбирает тип, к которому свойство крепится |

Все поведения снимают подписки, когда элемент уходит из дерева, и собирают заново, когда он возвращается (смена
вкладки, пересборка шаблона, виртуализированная строка), и не запускают таймеров. Триггеры построены на
привязках: никакого вычисления кода на каждое изменение. Опечатка в `PropertyTrigger.Property`,
`KeyGesture.Key` или `KeyGesture.Modifiers` — исключение на объявлении, а не элемент, который молча ждёт того,
чего не случится.

## Адаптивная раскладка

Одна вьюха, три формы. `ResponsiveContent` выбирает тело по ширине, в которую его уложили: compact до 600,
normal от 600 до 1024, wide от 1024.

```xml
<keel:ResponsiveContent>
    <keel:ResponsiveContent.CompactContent>
        <Grid> одна колонка </Grid>
    </keel:ResponsiveContent.CompactContent>
    <keel:ResponsiveContent.WideContent>
        <Grid> рейл, список и содержимое </Grid>
    </keel:ResponsiveContent.WideContent>
</keel:ResponsiveContent>
```

Класс без своего тела берёт следующее более узкое, поэтому два тела закрывают три класса. Пороги лежат в
одном месте, поэтому все экраны переключаются на одной ширине; текущий класс доступен как `SizeClass`
для стиля или триггера. Тела меняются при изменении размера и повороте телефона без всякой обвязки.

Класс не обязана измерять каждая часть экрана. `ApplicationRoot` публикует его вместе с ориентацией как
наследуемые attached-свойства `Adaptive`, поэтому стиль или поведение ниже читает одно значение:

```xml
<StackPanel Spacing="8" keel:VisibleWhen.Class="Wide"> рейл рядом с содержимым </StackPanel>
```

Часть с `VisibleWhen.Class` остаётся скрытой, пока хост показывает другой класс, поэтому одна разметка держит
вместе компактную, обычную и широкую части вместо обёртки на каждую форму.

Две панели одного экрана — это `MasterDetail`: бок о бок начиная с обычного класса, деталь одна поверх
списка ниже него. `TryGoBack` сообщает, что деталь закрывает список, — системный «назад» или экранная стрелка
зовёт его, и модель экрана сама снимает выбор, поэтому деталь с односторонней привязкой не перезаписывается.

```xml
<keel:MasterDetail Master="{Binding List}" Detail="{Binding SelectedItem}" MasterWidth="320"/>
```

## Потоки

Фреймворк ничего не опрашивает и не блокирует. `SetProperty` поднимает событие в вызывающем потоке, и
уведомления `[DependsOn]` — тоже. Avalonia не гарантирует, что скалярное обновление привязки придёт в
UI-поток, а коллекции нужно менять там.

* `Debouncer` возвращается в поток, где его вызвали, поэтому его действие может трогать привязки.
* `Throttler` выполняет действие сразу, в вызывающем потоке.
* `IUiDispatcher` — единственный шов до UI-потока: `IsOnUiThread`, `Post`, `InvokeAsync`.
* Долгая работа — `AsyncRelayCommand`, `BusyState.RunAsync` или `async`-метод с `await`. Никогда
  `Task.Wait()` и `Task.Delay(...).Wait()`: они блокируют поток пула.

## Внедрение зависимостей

`Microsoft.Extensions.DependencyInjection` — корень композиции:

* `ConfigureServices(IServiceCollection)` в `ConfigurableApplication` — ваши регистрации; они выполняются
  до сборки провайдера.
* **Регистрация приложения всегда побеждает — до или после `AddKeel*`.** Голова заменяет только
  дескрипторы, которые зарегистрировал сам Keel; если приложение регистрирует порт несколько раз,
  действует обычное правило контейнера — побеждает последняя регистрация.
* Провайдер собирается с `ValidateOnBuild`: отсутствующая зависимость падает на старте, а не на первом
  переходе.
* `AppContainer` — обычный `IServiceProvider`; никакого API контейнера учить не нужно.

| Сервис | Время жизни |
|---|---|
| `INavigationService` | singleton (корневой стек) |
| `IWindowService`, `IDialogService`, `IOverlayService`, `IViewFactory`, `IUiDispatcher` | singleton |
| `IMediaBlobStore` (файловый кэш байтов медиа) | singleton; ядро и веб-пакет регистрируют заглушку с `IsSupported` = `false` |
| `IAppStorage`, `ISettingsStore` | singleton |
| `IBackgroundSession` (процесс живёт, пока идёт работа) | singleton |
| `IFragmentService` (он же `ITypedFragments`, `IFragmentSlots`, `IFragmentStore`) | scoped, один на экран |
| `IMessengerService` | scoped, один на экран |
| `ViewModel` | scoped |
| `WindowViewModel` | singleton |
| `Fragment` | transient, создаётся фабрикой |

Три порта — исключение: голова заменяет их, даже если приложение зарегистрировало свою реализацию, потому
что вся голова построена вокруг того же объекта и подмена оставила бы её несогласованной:

| Порт | Голова, которая заменяет | Почему |
|---|---|---|
| `IPictureInPictureHost` | `AddKeelAndroid`, `AddKeelIos` | привязан к активности или к слою плеера вызова |
| `INotificationService` | `AddKeelAndroid`, `AddKeelIos` | ставит делегат, принимающий нажатие, и служба разрешений строится поверх этого экземпляра |
| `IBackgroundSession` | `AddKeelAndroid` | foreground-служба владеет уведомлением и активностью |

Регистрация, которую приложение делает **после** вызова, всё равно оказывается последним дескриптором типа
сервиса и побеждает по обычному правилу контейнера: голова заменяет только то, что находит при запуске.

Остальные порты живут по правилу выше: `IDialogHost`, `IUiDispatcher`, `IWindowService`,
`IWindowPlacementStore`, `ICapabilityService`, `IPermissionService`, `IConnectivityService`, `ISecureStore`,
`IMediaBlobStore`, `IAppStorage`, `ISettingsStore`, `IShareService`, `IPhotoService` и `IWebStorage`. Та же
политика доступна голове третьей стороны — `KeelDefaults.ReplaceKeelDefault`/`ForceKeelDefault`;
`IKeelDefault` помечает реализации, которые поставляет сам Keel.

Типы экранов берут регистрацию, которую генератор написал на компиляции, — без рефлексии, поэтому
trimming и NativeAOT видят каждую модель:

```csharp
protected override IKeelRegistration? Registration => Keel.Generated.KeelRegistration.Instance;

// Плагины, которых компилятор не видит, сканируются дополнительно
protected override Assembly[] PluginAssemblies => [typeof(FeatureModule).Assembly];
```

Без этой строки работает сканирование сборок: точка входа плюс загруженные сборки, которые ссылаются на
Keel. `ForceLoadAssemblies()` нужен, только если модели лежат в сборке, до которой ещё никто не
дотронулся.

## Настройки на старте

Всё, что приложение задаёт один раз, живёт в `KeelOptions`:

```csharp
protected override void ConfigureServices(IServiceCollection services)
{
    services.ConfigureKeel(options =>
    {
        options.ErrorText = exception => localizer["error", exception.Message];
        options.UnhandledError = exception => logger.LogError(exception, "фоновая операция");
    });

    services.AddSingleton<IOrderRepository, OrderRepository>();
}
```

`AddKeel(options => ...)` и `AddKeelAvalonia(options => ...)` принимают тот же делегат, если контейнер
собирается вручную. Настройки читаются без блокировок, поэтому задавайте их до первого окна.

`RaisePortEventsOnUiThread` по умолчанию `true`: события портов — `ConnectivityChanged` и `Stopped` —
маршалятся в UI-поток, поэтому обработчик может менять вью-модель напрямую. Поставьте `false` голове, у
которой в процессе нет UI и нужен поток платформы, — например, службе Android без активности.

## Данные для дизайнера

```csharp
[DesignData(nameof(CreateDesign))]
public sealed partial class InboxViewModel : ViewModel
{
    public static InboxViewModel CreateDesign() => new() { Items = SampleItems() };
}
```

```xml
<views:InboxView
    d:DataContext="{x:Static vm:InboxViewModel.DesignInstance}" />
```

Генератор добавляет `public static InboxViewModel DesignInstance`. Фабрика должна быть `static`, без
параметров и возвращать сам тип — иначе это ошибка компиляции. Экземпляр создаётся один раз и не должен
делать сетевых вызовов.

## Тестирование

Модель экрана тестируется без оконной системы: тестовые двойники лежат в `src/Keel.Testing` (это проект
репозитория, а не пакет) и подключаются ссылкой на проект.

```csharp
using var provider = TestServices.Build(services => services.AddScoped<OrderViewModel>());
var dispatcher = provider.GetRequiredService<RecordingUiDispatcher>();

var screen = provider.CreateScope().ServiceProvider.GetRequiredService<OrderViewModel>();
await screen.LoadAsync(CancellationToken.None);

dispatcher.RunPending();   // выполняет то, что модель отправила в UI-поток
```

`TestServices` собирает контейнер с `ValidateOnBuild`, `RecordingUiDispatcher` копит работу вместо
реального диспетчера, `DelegateDialogHost` отвечает на диалог без окна, `NavigationRecorder` записывает
переходы, `TestOverlayService` показывает оверлеи без хоста.

## Trimming и NativeAOT

Ядро помечено как AOT-совместимое: `[Observable]`, `[Command]`, `[DependsOn]`, `[View]`, `[DesignData]`, а
также `[Accessible]`, `[Route]` и `[Dialog]` работают на компиляции, план проверки формы генерируется как
делегаты и экземпляры атрибутов, таблицы маршрутов и диалогов — `switch` по литералам, таблица видов сравнивает значения `Type`. Слабые подписки шины
переходят с `Expression.Compile` на `MethodInfo.CreateDelegate`, когда динамический код недоступен. Генератор
пишет `DynamicDependency` для каждого типа с `[View]`, поэтому триммингованная сборка сохраняет конструкторы,
которыми фабрика создаёт вьюхи. В рабочем пути единственное место, где фреймворк рефлексит по чужим типам, —
сканирование сборок в `AddKeel`; приложение с триммингом использует регистрацию генератора и держит модели
укоренёнными.

Обе сборки помечены как совместимые с триммингом и AOT, анализаторы запускаются на каждой сборке.
Единственное исключение — `EventToCommand` и `EventTrigger`: событие и тип его аргументов известны только
из XAML, поэтому подписка строится рефлексией. Оба объявляют это требование и в триммингованном или
NativeAOT приложении бросают `NotSupportedException` с объяснением; там вместо имени события в XAML
привязывайте команду во вью.

## Android и iOS

Мобильное приложение — то же приложение Keel на другом лайфтайме: модели, навигация, части, оверлеи и
валидация не меняются, меняются вход и то, чего на телефоне нет.

### Вход

Телефон поднимает `AndroidApp`/`iOSApp`, которое стартует Avalonia с обычным `ConfigurableApplication`:

```csharp
// AndroidApp.cs
[Application(Label = "Keel")]
public class AndroidApp : AvaloniaAndroidApplication<App>
{
    public AndroidApp(nint javaReference, JniHandleOwnership transfer)
        : base(javaReference, transfer) { }
}

// MainActivity.cs
[Activity(Label = "Keel", MainLauncher = true,
          Theme = "@android:style/Theme.Material.Light.NoActionBar",
          ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity
{
    public static MainActivity? Current { get; private set; }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        Current = this;                 // контейнер собирается внутри base.OnCreate
        base.OnCreate(savedInstanceState);

        if (Avalonia.Application.Current is App { AppContainer: { } services })
        {
            _notifications = services.GetService(typeof(INotificationService)) as AndroidNotificationService;
            _permissions = services.GetService(typeof(IPermissionService)) as AndroidPermissionService;
            _notifications?.HandleIntent(Intent);   // запуск по нажатию на уведомление
        }
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        _notifications?.HandleIntent(intent);
    }

    public override void OnRequestPermissionsResult(int code, string[] permissions, Permission[] results)
    {
        base.OnRequestPermissionsResult(code, permissions, results);

        if (_permissions?.HandleResult(code, results) != true)
        {
            _notifications?.OnPermissionResult(results.Length > 0 && results[0] == Permission.Granted);
        }
    }
}
```

`App` отличается от десктопного только лайфтаймом и регистрацией портов:

```csharp
public partial class App : Keel.Hosting.ConfigurableApplication
{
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

    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddKeelAndroid(MainActivity.Current!);          // на iOS: services.AddKeelIos()
        services.Replace(ServiceDescriptor.Singleton<IDialogHost, OverlayDialogHost>());
    }
}
```

`AddKeelAndroid` регистрирует платформенные порты — `IPictureInPictureHost`, `INotificationService`,
`IPermissionService`, `IBackgroundSession`, `IShareService` и `IPhotoService` —
и меняет десктопный набор возможностей на `AndroidCapabilities`; `AddKeelIos(layer)` регистрирует порты и
принимает слой плеера для PiP. Три из них — хост picture-in-picture, уведомления и фоновая сессия —
заменяются, даже если приложение зарегистрировало свои: голова построена вокруг активности и того же
экземпляра уведомлений; остальные порты живут по правилу из раздела выше, и регистрация приложения
побеждает. Остальное регистрирует `AddKeelAvalonia`.

### Корень

```xml
<UserControl xmlns:views="clr-namespace:Keel.Views;assembly=Keel.Avalonia">
    <views:ApplicationRoot Content="{Binding Current}" />
</UserControl>
```

Тот же контрол, что в окне десктопа. Он сам берёт контейнер через `IKeelApplication`, рисует оверлеи,
держит safe area и отправляет системный «назад» в `IBackRouter` — отдельного кода не нужно.

### Диалоги, оверлеи, back

* диалоги — `OverlayDialogHost` (одна регистрация, см. выше): `IDialogService` рисует их оверлеями;
* оверлеи — `IOverlayService` и `OverlayOptions` без изменений; safe area учитывается по умолчанию;
* back — жест и системная кнопка идут в `BackRequestHandler`: сначала закрывается верхний оверлей, затем
  вложенный стек, затем корневой;
* PiP — `IPictureInPictureHost.TryEnter(viewModel)`, при `IsSupported`;
* уведомления — `INotificationService`, см. раздел «Уведомления»;
* богатые уведомления — `IRichNotificationService` поверх `NotificationCompat`, см. «Богатые уведомления на Android»;
* разрешения — `IPermissionService` для камеры, микрофона и уведомлений, см. подраздел «Разрешения»;
* поделиться и фото — `IShareService` поверх `ACTION_SEND` и `IPhotoService` поверх
  `ACTION_IMAGE_CAPTURE`, см. «Поделиться и фото»;
* фоновая работа — `IBackgroundSession` поверх foreground-службы; манифест объявляет службу и её
  тип, см. раздел «Фоновая сессия»;
* сеть — `IConnectivityService` поверх `ConnectivityManager` с `NET_CAPABILITY_VALIDATED`, см. раздел
  «Состояние сети».

### Что умеет приложение

Набор — свойство головы, а не вьюхи: `ICapabilityService` отвечает, что умеет эта сборка, а `ApplicationRoot`
публикует набор в `keel:VisibleWhen.Capability`. Кнопка, чью возможность никто не объявил, остаётся скрытой,
поэтому голова объявляет только то, что действительно делает:

| Голова | `OpenLink` | `Share` | `Clipboard` | `Notifications` | `PickFiles` | `TakePhoto` |
|---|:-:|:-:|:-:|:-:|:-:|:-:|
| Десктоп (`AddKeelAvalonia`) | ✓ | — | ✓ | — | ✓ | — |
| Android (`AddKeelAndroid`) | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| Веб (`AddKeelWeb`) | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |

`AndroidCapabilities` наследует `MobileCapabilities` и берёт каждый флаг из порта, зарегистрированного в
контейнере, — `INotificationService.IsSupported`, `IShareService.IsSupported` и `IPhotoService.IsSupported`, —
поэтому `VisibleWhen.Capability="Notifications"`, `"Share"` и `"TakePhoto"` не могут разойтись с телефоном.
Устройство без камеры или манифест без запроса камеры не объявляют `TakePhoto`, и кнопка остаётся скрытой,
а не делает ничего. Голова iOS пока держит десктопный набор: порт уведомлений у неё есть, объявления ещё нет.

Разрешения — отдельный порт: `IPermissionService` спрашивает камеру, микрофон и уведомления во время работы, а
записи манифеста и передача `OnRequestPermissionsResult` описаны в подразделе «Разрешения».

### Чего на телефоне нет

| Есть на десктопе | На телефоне |
|---|---|
| `IWindowService` | `IsSupported` = `false`, вызов бросает `NotSupportedException`; окно заменяет оверлей |
| `TrayIcon`, `WindowState`, заголовки окон | нет |
| `EnterKeyCommand`, `KeyGesture`, `PasteFiles` | бессмысленны без клавиатуры; для касания есть `LongPressCommand` и `HoldCommand` |
| `NativeSurface` с `Surface` | наоборот, здесь он особенно нужен: видео идёт нативной поверхностью |

### Настройки и сеть

`JsonWindowPlacementStore` и вообще файловые настройки работают: на Android и iOS это каталог самого
приложения. Для системных настроек (например, `NSUserDefaults` или `Preferences`) зарегистрируйте свой сервис
— фреймворк их не подменяет. Токен сессии и ключ держит `ISecureStore`: Keystore на Android и Keychain на iOS
— см. «Секреты» в разделе «Хранилище и настройки».

Android 9 и новее запрещает незашифрованный HTTP: для локального сервера добавьте
`android:usesCleartextTraffic="true"` в манифест или `network_security_config`. Это касается и gRPC по h2c.

## Веб

Приложение в браузере — то же приложение Keel на браузерном лайфтайме: модели, навигация, части, оверлеи и
валидация не меняются; меняются точка входа, корень и порты.

### Вход

Голова — проект `Microsoft.NET.Sdk.WebAssembly` под `net10.0-browser`:

```csharp
internal static class Program
{
    private static Task Main(string[] args) => AppBuilder.Configure<App>()
      .WithInterFont()
      .StartBrowserAppAsync("out");
}
```

`App` — обычный `ConfigurableApplication`; отличаются только регистрация портов и лайфтайм:

```csharp
public partial class App : Keel.Hosting.ConfigurableApplication
{
    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();
        this.UseKeelDataTemplates();

        // Подписка на стек живёт в конструкторе, поэтому корень создаётся до первой навигации.
        var root = AppContainer!.GetRequiredService<WebRootViewModel>();
        AppContainer!.GetRequiredService<INavigationService>().NavigateTo<ShellViewModel>();

        if (ApplicationLifetime is ISingleViewApplicationLifetime single)
        {
            single.MainView = new MainView { DataContext = root };
        }
    }

    protected override IReadOnlyList<Type> RegisterServices(IServiceCollection services) =>
      services.AddKeelWeb(Registration!, PluginAssemblies);
}
```

`AddKeelWeb` — это `AddKeelAvalonia` плюс порты страницы:

* `IDialogHost` — `OverlayDialogHost`, потому что окон у страницы нет;
* `ICapabilityService` — `OpenLink`, `Clipboard`, `PickFiles` и `Notifications`, плюс `Share` и `TakePhoto`,
  когда они есть у браузера;
* `INotificationService` — `WebNotificationService` поверх Notification API браузера;
* `IShareService` — `WebShareService` поверх `navigator.share`, см. «Поделиться и фото»;
* `IPhotoService` — `WebPhotoService` поверх `<input type="file" accept="image/*" capture>`, см. тот же раздел;
* `IPermissionService` — `WebPermissionService`: уведомления через Permissions API страницы, камера и микрофон
  — `NotSupported`, см. подраздел «Разрешения»;
* `IWindowPlacementStore` — `WebWindowPlacementStore` поверх `localStorage`;
* `IBackRouter` — `WebBackRouter`: та же цепочка, подключённая к кнопке «назад» вкладки;
* `IWebStorage` — `localStorage` как хранилище «ключ-значение» для приложения;
* `IMediaBlobStore` — `NoopMediaBlobStore`: порт есть в контейнере, `IsSupported` равен `false`, а запись
  отвечает `false`, поэтому страница качает байты заново, а не хранит их.

### Корень

Тот же `ApplicationRoot`, что на десктопе и на телефоне: экран, оверлеи, системный back и safe area. Единое
представление — одна строка:

```xml
<views:ApplicationRoot Content="{Binding Current}" />
```

### Что у страницы есть, а чего нет

| На десктопе | В странице |
|---|---|
| `IWindowService` | `IsSupported` = `false`, вызов бросает `NotSupportedException`; окно заменяет оверлей |
| уведомление закрытого приложения | уведомление живёт, пока открыта вкладка; тап возвращает вкладку |
| папка для настроек | `IWebStorage` и `IWindowPlacementStore` используют `localStorage` |
| системный жест «назад» | кнопка «назад» вкладки проходит ту же цепочку: верхний оверлей, вложенный стек, корневой стек |
| файловая система | нет; выбранный файл приходит из файлового диалога браузера |
| действие «поделиться» | `navigator.share` только в защищённом контексте и с жестом пользователя; иначе `Share` не объявлен |
| камера | `<input type="file" accept="image/*" capture>`: на телефоне камера, на десктопе файловый диалог |
| дисковый кэш байтов медиа | `IsSupported` = `false`, запись отвечает `false`: приложение качает заново |
| фоновая сессия | `IsSupported` = `false`: вкладка живёт, пока открыта, а service worker — вне Keel |

Модуль моста скомпилирован в пакет и импортируется как `data:`-URL: голове не нужен файл рядом с `index.html`,
а сборка не переименовывает его в хэш. Странице, чья политика содержимого запрещает `data:` в `script-src`,
нужно зарегистрировать свой мост.

### Настройки и сеть

`localStorage` переживает перезагрузку вкладки и исчезает вместе с профилем браузера. Секрет держит
`ISecureStore`: WebCrypto шифрует его, а неизвлекаемый ключ живёт в IndexedDB, поэтому копия `localStorage`
без базы браузера не открывает ничего — см. «Секреты» в разделе «Хранилище и настройки». Страница по HTTPS
не может обращаться к сервису по обычному HTTP: смешанное содержимое блокируется, поэтому API — либо HTTPS,
либо того же источника. gRPC поверх h2c требует терминатора TLS перед ним.

Сеть страницы — `IConnectivityService` поверх `navigator.onLine` и его событий `online` и `offline`: браузер
сообщает, что у него есть сетевой стек, а не что сервер отвечает — см. раздел «Состояние сети».

## Примеры и сборка

* `samples/AvaloniaApp` — демонстрационное приложение: рейл из четырнадцати разделов, светлая и тёмная темы
  и переключатель русского и английского, один экран на группу возможностей — capabilities, формы с `Field`,
  лента с `LatestOperation`, команды, шина сообщений, список и деталь с частями, оверлеи, диалоги и окна,
  уведомления, адаптивная раскладка и галерея кода с номерами строк и подсветкой, которая следует за темой.
  Переключатель над кнопкой темы меняет язык всего демо: разметка читает тексты из ресурсов и меняется
  сразу, а открытый раздел открывается заново, чтобы строки, собранные моделью экрана, появились сразу на
  новом языке. Каждый раздел — `[Route]`, поэтому `AvaloniaApp --smoke=feed` открывает его сразу, а
  `--smoke` — первый.
* `samples/AvaloniaMobile` — голова Android на тех же контролах: `ApplicationRoot`, диалог оверлеем,
  уведомление и PiP. В решение не входит, чтобы сборка десктопа не требовала Android SDK.
* `samples/AvaloniaWeb` — та же галерея головой на WebAssembly: экраны и модели десктопного демо
  компилируются из его файлов, поэтому изменение доходит до обеих голов, плюс свой раздел — порты страницы.
  `dotnet run --project samples/AvaloniaWeb` поднимает её, а `?smoke=web` открывает веб-раздел сразу.

```bash
dotnet build
dotnet test tests/Keel.Tests/Keel.Tests.csproj                        # ядро, любая ОС
dotnet test tests/Keel.Avalonia.Tests/Keel.Avalonia.Tests.csproj      # Avalonia без окна, любая ОС
dotnet test tests/Keel.Generators.Tests/Keel.Generators.Tests.csproj  # генераторы ядра
dotnet test tests/Keel.Avalonia.Generators.Tests/Keel.Avalonia.Generators.Tests.csproj
```

Мобильная голова собирается отдельно — ей нужны рабочая нагрузка `android` и Android SDK с платформой,
которую ждёт workload (`ANDROID_HOME`):

```bash
dotnet build samples/AvaloniaMobile/AvaloniaMobile.csproj -c Release
# пакет ложится в bin/Release/net10.0-android/com.example.keelmobile-Signed.apk
```

Пакет богатых уведомлений компилируется только под Android, поэтому и собирается отдельно, как мобильная
голова: в решение он не входит, чтобы сборка десктопа не требовала Android SDK, а `scripts/pack.sh` упаковывает
и проверяет его вместе с семейством. Его XML-документация проверяется компилятором.

Веб-голове нужна рабочая нагрузка `wasm-tools`:

```bash
dotnet publish samples/AvaloniaWeb/AvaloniaWeb.csproj -c Release
# приложение ложится в bin/Release/net10.0-browser/publish/wwwroot
```

## Лицензия

MIT — см. [LICENSE](LICENSE).
