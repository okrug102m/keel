# Keel

[![build](https://github.com/okrug102m/Keel/actions/workflows/build.yml/badge.svg)](https://github.com/okrug102m/Keel/actions/workflows/build.yml)

**Русский** · [English](README.md)

Keel — MVVM-фреймворк для Avalonia. Вы пишете модель экрана и его разметку, а фреймворк берёт на себя
обвязку: уведомления об изменениях, команды, навигацию со стеком, части экрана, шину сообщений, диалоги,
окна и оверлеи.

Всё, что можно вычислить на этапе компиляции, вычисляет генератор: `[Observable]`, `[Command]`, `[DependsOn]`
и `[DesignData]` не используют рефлексию в рантайме. `[View]` разрешается через таблицу, которую пишет
генератор (`IViewTable`); поиска по имени типа в рантайме нет. Фреймворк ничего не
опрашивает по таймеру, не ищет свойства по имени и не запускает фоновых потоков. Ядро не зависит от конкретной ОС,
поэтому код экрана один и тот же на десктопе и на телефоне.

`Keel.Avalonia` зависит от `Avalonia`, `Microsoft.Extensions.DependencyInjection` и
`System.Security.Cryptography.ProtectedData`; ядро — только от
`Microsoft.Extensions.DependencyInjection.Abstractions`. Все пакеты самодостаточны: ядро и генераторы
лежат внутри, отдельного пакета с ядром нет.

> **Новое в 5.4.0:** регистрация модулей со сгенерированными точками входа, fluent-builder
> `IKeelModuleBuilder` с группами экранов и фильтрами, keyed-пары с `KeyContent` и `BindByName`. Подробности —
> в разделе [Модули и привязка view](#модули-и-привязка-view).

## Содержание

1. [Установка](#установка)
2. [Первый экран](#первый-экран)
3. [Модель и представление](#модель-и-представление)
4. [Типовые задачи](#типовые-задачи)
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
20. [Состояние сети](#состояние-сети)
21. [Контролы](#контролы)
22. [Поведения, триггеры, конвертеры](#поведения-триггеры-конвертеры)
23. [Адаптивная раскладка](#адаптивная-раскладка)
24. [Потоки](#потоки)
25. [Модули и привязка view](#модули-и-привязка-view)
26. [Внедрение зависимостей](#внедрение-зависимостей)
27. [Настройки на старте](#настройки-на-старте)
28. [Данные для дизайнера](#данные-для-дизайнера)
29. [Тестирование](#тестирование)
30. [Trimming и NativeAOT](#trimming-и-nativeaot)
31. [Android и iOS](#android-и-ios)
32. [Веб](#веб)
33. [Примеры и сборка](#примеры-и-сборка)
34. [Лицензия](#лицензия)

## Установка

| Пакет | Платформа | Что внутри |
|---|---|---|
| `Keel.Avalonia` | `net10.0` | ядро, генераторы `[Observable]`/`[Command]` и `[StyledProperty]`/`[DirectProperty]`/`[AttachedProperty]`, `ConfigurableApplication`, привязка модели к представлению, контролы, поведения, триггеры, конвертеры |
| `Keel.Avalonia.Android` | `net10.0-android` | системный picture-in-picture и уведомления Android; зависимость на `Keel.Avalonia` |
| `Keel.Notifications.Android` | `net10.0-android` | расширенные уведомления: каналы, раскладка переписки, кнопки, ответ из шторки, прогресс и уведомление на весь экран; зависимость на `Keel.Avalonia.Android` |
| `Keel.Avalonia.iOS` | `net10.0-ios` | системный picture-in-picture и уведомления iOS; зависимость на `Keel.Avalonia` |
| `Keel.Avalonia.Web` | `net10.0-browser` | диалоги оверлеями, возможности браузера, `localStorage`, кнопка «назад» вкладки и Web Notifications; зависимость на `Keel.Avalonia` |

```bash
dotnet add package Keel.Avalonia
dotnet add package Keel.Avalonia.Android   # мобильные порты: только для проекта на Android
dotnet add package Keel.Notifications.Android   # расширенные уведомления поверх проекта Android
dotnet add package Keel.Avalonia.iOS       # или для проекта на iOS
dotnet add package Keel.Avalonia.Web       # или для проекта на WebAssembly
```

Нужен .NET 10. Мобильные пакеты требуют рабочих нагрузок `android` и `ios`. Веб-проект собирается и пакуется
без `wasm-tools`; эта нагрузка нужна только для публикации с native/AOT-ассетами. Остальные зависимости
подтягиваются сами: `Avalonia` и `Microsoft.Extensions.DependencyInjection`.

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

В окне достаточно одного контрола: экрана, оверлеев поверх него, системного «назад» и safe area.

```xml
<Window xmlns:views="clr-namespace:Keel.Views;assembly=Keel.Avalonia">
    <views:ApplicationRoot Content="{Binding Current}" />
</Window>
```

Та же разметка подходит для единственного представления на телефоне (см. «Android и iOS»): `ApplicationRoot` не знает,
в чём он лежит.

В остальном приложения не различаются: одни и те же модели, разметка отличается только пространством имён
`keel`.

## Модель и представление

Модель экрана наследует `ViewModel`, представление — обычный `UserControl`. Связь объявляется один раз, атрибутом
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

`x:DataType` задаёт тип привязок: Avalonia по умолчанию компилирует их, и `{Binding}` без известного типа
становится ошибкой сборки (`AVLN2100`). Этот режим стоит сохранить: компилятор проверяет привязки, а тримминг
их не удаляет. Достаточно указать `x:DataType` на корне представления, а шаблон внутри
`ItemsControl.ItemTemplate` так же называет тип своего элемента. Если проект не может указать тип разметки,
он может вернуться к рефлексии через `AvaloniaUseCompiledBindingsByDefault=false`.

`UseKeelDataTemplates()` превращает каждую пару в `DataTemplate`, поэтому `HomeViewModel` рисуется
`HomeView` в любом `ContentControl`. Пару даёт таблица, которую генератор регистрации пишет из `[View]` на
этапе компиляции: фабрика сравнивает типы и не читает атрибуты или имена типов в рантайме. Для модели без пары
показывается заметная заглушка `FallbackView`, а не пустое место.

## Типовые задачи

Ниже — короткие рецепты для повседневной работы. Полные контракты, ограничения и различия платформ — в
тематических разделах.

### 1. Свойство, которое уведомляет

```csharp
[Observable]
public partial int Count { get; set; }
```

Генератор создаёт поле, сеттер и сравнение с предыдущим значением. Уведомление уходит только при реальном
изменении.

### 2. Свойство, вычисленное из других

```csharp
[Observable]
public partial string? Query { get; set; }

[DependsOn(nameof(Query))]
public bool IsEmpty => string.IsNullOrEmpty(Query);
```

Зависимость объявляется один раз — на вычисляемом члене. `[DependsOn]` срабатывает на любое уведомление
источника, в том числе на ручной `OnPropertyChanged` и на изменение внутри вложенного объекта, который
реализует `INotifyPropertyChanged`.

### 3. Команда с `CanExecute`

```csharp
[Command(CanExecute = nameof(CanSave))]
private void Save() { ... }

public bool CanSave => !string.IsNullOrEmpty(Name);
```

Метод `Save()` превращается в свойство `SaveCommand`; метод, возвращающий `Task`, — в `AsyncRelayCommand`.
Команда создаётся при первом обращении, предикат и пересчёт `CanExecute` тоже генерируются.

### 4. Экран и его шаблон

```csharp
[View(typeof(HomeView))]
public sealed partial class HomeViewModel : ViewModel;
```

`UseKeelDataTemplates()` добавляет шаблон для каждой пары `[View]`; отдельные блоки `DataTemplate` в `App.axaml`
не нужны.

### 5. Долгая операция с занятостью и ошибкой

```csharp
public BusyState Loading { get; } = new(
  exception => $"Не удалось выполнить: {exception.Message}",
  exception => logger.LogWarning(exception, "операция не удалась"));

[Command]
private Task LoadAsync(CancellationToken token) => Loading.RunAsync(LoadCoreAsync, token);

// <keel:BusyHost State="{Binding Loading}">
//   <ListView ItemsSource="{Binding Items}" />
// </keel:BusyHost>
```

Состояние операции — один объект вместо набора `IsBusy`/`Error`. Отмена не считается ошибкой и в `Error` не
попадает. Исключение сохраняется для лога и для представления, а текст ошибки берётся из форматтера, поэтому
локализация остаётся в приложении.

### 6. Список, который загружается

```csharp
Items.ReplaceAll(await api.LoadAsync(token));
```

Одна замена содержимого даёт одно событие `Reset`, а не серию `Add`/`Remove`.

```xml
<ListView ItemsSource="{Binding Items}" />
```

### 7. Часть экрана

```xml
<keel:TypeContent Data="{x:Type vm:ChartViewModel}" />
```

Контейнер создаёт часть в scope экрана, а представление выбирается по шаблону. Часть получает зависимости
через конструктор, живёт столько же, сколько экран, и приостанавливается вместе с ним.

### 8. Связь части с экраном

```csharp
// в части:
[Command]
private void Open() => events.Publish(new OrderOpened(orderId));

// в экране, который её показывает:
events.Subscribe<OrderOpened>(message =>
  navigation.NavigateTo<OrderViewModel>(message.Id.ToString(), saveHistory: true));
```

Часть публикует событие, а экран решает, что с ним делать. Подписка держит цель слабо и снимается сама, если
экран не освободили явно.

### 9. Диалог с результатом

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

// в экране:
var name = await dialogs.ShowAsync<GreetingViewModel, string>();
Status = name is null ? "отменено" : $"привет, {name}";
```

Диалог — обычная модель, а вызывающий ждёт результат: отдельное окно, событие закрытия и флаг «результат уже
прочитан» не нужны.

### 10. Поле поиска с задержкой

```csharp
private readonly Debouncer _search = new();

partial void OnQueryChanged(string? value) =>
  _search.Debounce(TimeSpan.FromMilliseconds(300), () => Status = $"поиск: {value}");
```

Одно поле живёт столько же, сколько модель. Отложенное действие возвращается в тот поток, где его запланировали.

### 11. Валидация

```csharp
public partial class OrderViewModel : ValidatableBase
{
    [Observable]
    [Required]
    [StringLength(20, MinimumLength = 3)]
    public partial string? Number { get; set; }
}
```

Атрибуты `DataAnnotations` проверяются в сгенерированном сеттере. Представлению не нужно знать о валидации:
Avalonia показывает ошибки сама.

```xml
<TextBox Text="{Binding Number, UpdateSourceTrigger=PropertyChanged}" />
```

### 12. Подтверждение поверх окна

```csharp
var answer = await overlays.ShowAsync<ConfirmViewModel, bool>(
  new OverlayOptions { Placement = OverlayPlacement.Center, Width = 360 });
```

Вопрос показывается слоем над содержимым; отдельное окно и переход в него не нужны.

## Уведомления об изменениях

`BindableBase` поднимает `PropertyChanged`, когда сеттер сообщает о реальном изменении
(`EqualityComparer<T>.Default`). Сгенерированный сеттер `[Observable]` записывает поле и использует заранее
созданные аргументы события, поэтому присваивание не создаёт их заново; ручной сеттер может использовать `SetProperty`.
Свойство пишется одной строкой; генератор добавляет поле и сеттер:

```csharp
public partial class ProgressViewModel : ViewModel
{
    [Observable]
    public partial double Progress { get; set; }
}
```

Тот же сеттер можно написать вручную:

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
подписчик `PropertyChanged`, и то же делает чтение свойства команды. Представление, которое привязало только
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
используют только как источник элементов, ничего не стоит. Зависимости — на один уровень: элемент, внутри
которого лежит ещё одна коллекция, не отслеживается. Сам вычисляемый член по-прежнему пересчитывается
целиком, а изменение из фонового потока приходит в этом потоке, как и любое другое уведомление.

При массовом обновлении на каждую строку приходит отдельное изменение, поэтому цикл по списку заставляет
член пересчитываться на каждой строке — квадратичная сложность. `Batch()` собирает изменения и поднимает одно на
выходе; состав при этом не откладывается, и представление сразу видит добавленные и удалённые строки:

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
сбой команды не теряется. Отмена не считается сбоем. Флаги:

| Флаг | Смысл |
|---|---|
| `CanExecute` | имя `bool`-свойства или метода; для команды с параметром — метод с тем же параметром |
| `RequiresValid` | `CanExecute` дополнительно требует, чтобы у модели не было ошибок валидации |
| `AllowConcurrent` | повторный вызов запускает второй прогон вместо игнорирования |
| `RethrowOnTask` | ошибка остаётся в задаче, а не только в `ExecutionFailed` |
| `WithCancelCommand` | рядом появляется `<Имя>CancelCommand` |

`RequiresValid` заменяет ручной предикат и подписку на `ErrorsChanged`: команда сама выключается, пока
форма невалидна, и пересчитывается при каждом изменении ошибок.

Команду можно объявить и вручную: `new RelayCommand(Save, () => CanSave)`.

Ошибки в объявлении ловит компилятор: не-`partial` класс, метод с двумя параметрами или неизвестное имя в
`CanExecute` — диагностики `KEEL001`…`KEEL053`.

## Валидация

`ValidatableBase` реализует `INotifyDataErrorInfo` поверх атрибутов `System.ComponentModel.DataAnnotations`.
Сгенерированный сеттер проверяет свойство на каждой записи, поэтому представление показывает ошибку сразу:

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

План формы — какие члены несут атрибут, как их прочитать и сами экземпляры атрибутов — пишется на этапе компиляции
для каждой `partial`-модели. Поэтому сеттер проверяет одно значение через `Validator.TryValidateValue` по
сгенерированным атрибутам, а проверка всей формы перед сохранением идёт по плану: рефлексия не используется ни
там, ни там. Тип, который генератор не видел, сохраняет отражённый план, и оба пути дают одинаковые сообщения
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
так что доступность работает и без объявлений.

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

`[CompareWith]` сверяет подтверждение с источником. Атрибут ставится на член, который показывает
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
Атрибут проверки ставится на partial-свойство: на `[Observable]`-поле он никогда не сработает — это `KEEL023`;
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

`Items` — коллекция, к которой привязано представление; `HasMore` становится `false` после страницы короче размера,
а `RefreshAsync` очищает её и загружает первую страницу заново. Два одновременных вызова не запускают два
запроса.

`PagedList` привязывается к этому источнику и берёт на себя обвязку списка: запрашивает следующую страницу
около конца, вызывает `AutoLoad` для первой, пробрасывает `ItemTemplate` и `SelectedItem`, показывает пустое,
занятое и ошибочное состояния в том же контроле.

```xml
<keel:PagedList Source="{Binding Feed}" ItemTemplate="{StaticResource RowTemplate}">
    <keel:PagedList.EmptyContent>
        <keel:EmptyState IsActive="True" Title="Пока ничего нет" />
    </keel:PagedList.EmptyContent>
</keel:PagedList>
```

`IsLoading`, `HasMore` и `IsEmpty` читаются с контрола; `RetryCommand`, `BusyContent` и `ErrorTemplate`
работают так же, как у `BusyHost`. Строки и состояние загрузки по-прежнему принадлежат источнику.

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

Операция с результатом — `AsyncState<T>`: то же состояние занятости плюс последнее успешное
значение. Неудачное обновление не стирает данные, а отмена не считается ошибкой. При перекрывающихся
запусках значение публикует только последний запущенный: более старый, завершившийся позже, его не заменит.

```csharp
public AsyncState<IReadOnlyList<Order>> Orders { get; } = new();

[Command]
private Task LoadAsync(CancellationToken token) =>
  Orders.RunAsync(async inner => await api.LoadAsync(inner), token);

// Пока идёт обновление, представление показывает Orders.Value; при ошибке появляется Orders.Error.
[DependsOn(nameof(Orders))]
public bool IsEmpty => !Orders.HasValue || Orders.Value!.Count == 0;
```

`AsyncContent` — те же четыре ветки в одном теге: экран, слой занятости, панель ошибки и заглушка «пусто».
`IsEmpty` решает приложение: для `AsyncState<T>` это обычно `HasValue && значение пустое`; ошибка важнее
«пусто», а идущая операция важнее обеих.

```xml
<keel:AsyncContent State="{Binding Orders}" IsEmpty="{Binding IsEmpty}"
                  RetryCommand="{Binding RetryCommand}">
    <ListView ItemsSource="{Binding Orders.Value}" />
    <keel:AsyncContent.EmptyContent>
        <keel:EmptyState IsActive="True" Title="Пока ничего нет" />
    </keel:AsyncContent.EmptyContent>
</keel:AsyncContent>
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

Запуск задачи без ожидания, при котором исключение не теряется:

```csharp
// [Command] Execute возвращает void, поэтому запуск «в фоне» — обычная практика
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
// При saveHistory: false старая история очищается только после создания нового экрана: неудачное
// создание оставляет старый экран текущим, а не пустой стек.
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
экрана приостанавливает и его части, возобновление — возобновляет.

Экран с несохранёнными изменениями может не отпускать: реализуйте `INavigationGuard`, и `Back`,
`NavigateTo` и `NavigateToCached` спросят его до того, как что-то изменять. Отказ оставляет экран
открытым, а стек — нетронутым.

```csharp
public sealed partial class EditorViewModel : ViewModel, INavigationGuard
{
    public Task<bool> CanLeaveAsync(CancellationToken cancellationToken = default) =>
      dialogs.ConfirmDiscardAsync(cancellationToken);
}
```

Синхронные `NavigateTo` и `Back` не блокируют поток: если все хуки завершаются сразу, вызов возвращается
после их завершения; иначе навигация продолжается в фоне, а вызов возвращается сразу. Ждите через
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
после `AddKeel` — вручную регистрировать не нужно. Поиск — это `switch` по строковым литералам: ни сканирования
на старте, ни рефлексии. Два экрана на одном маршруте и `[Route]` на типе, который не экран, — ошибки сборки
(`KEEL050`, `KEEL051`). `NavigateToAsync("маршрут")` отвечает `false` на неизвестный маршрут или на отказ
экрана закрыться, поэтому переход по ссылке не бросает исключение.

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
    <!-- боковая панель и список остаются в оболочке -->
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

Когда закрывать нечего, `TryGoBack()` возвращает `false`, и платформа обрабатывает событие по умолчанию —
без исключения.

## Части экрана

Часть — модель переиспользуемого фрагмента экрана. Она живёт в scope экрана и адресуется двумя способами.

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

Часть получает зависимости из контейнера через конструктор, а данные — через `CreateFragment`. Контролы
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

Публикация синхронная и не выделяет память, пока в канале нет асинхронных обработчиков. Если они есть,
`Publish` нельзя вызывать на UI-потоке: ожидание заблокировало бы поток, в котором продолжится обработчик,
поэтому вызов бросает `InvalidOperationException`; для этого случая есть `PublishAsync`. С фонового потока
`Publish` ждёт асинхронные обработчики, поэтому фоновый вызывающий остаётся синхронным.

`IApplicationMessenger` — второй канал, синглтон: сообщение, которое должно пережить экран (выход из
аккаунта, смена темы, вернувшееся соединение), публикуется здесь и доходит до подписчика другого экрана.
Правила подписки те же.

```csharp
// Экран подписывается на сообщение уровня приложения.
_subscriptions.Add(_application.Subscribe<SignedOut>(OnSignedOut));

// Любой экран публикует его.
_application.Publish(new SignedOut());
```

Подписку можно объявить атрибутом — тогда её ведёт сам экран:

```csharp
// Генератор подписывает при создании экрана и снимает подписку в OnDestroy.
[MessageHandler]
private void OnOrderUpdated(OrderUpdated message) => ...;

// Канал уровня приложения и UI-поток — параметрами атрибута.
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

Пункт меню, сочетание клавиш или восстановленная сессия обращаются к диалогу по имени и получают результат
в `object?`:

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
вызов `ShowAsync<TDialog, TResult>` работает так же: оба пути делят scope, хуки жизненного цикла и хост,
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
`OnCreated`/`OnDestroy`. Непустой `Id` выводит на передний план уже открытое окно вместо второго. `SizeToContent`
трактует `Width`/`Height` как максимум.

Позиции окон хранит `IWindowPlacementStore`; по умолчанию — JSON в каталоге настроек приложения, с
откатом во временный каталог. Сохранение не бросает исключений: при неудаче окно просто откроется там,
где открылось бы без сохранённой позиции.

На платформе без окон (телефон) `IsSupported` возвращает `false`, а `ShowAsync`/`ShowDialogAsync` бросают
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
два порта, а где на самом деле лежат байты, решает платформа:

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

`WriteTextAsync` делегирует в `TryWriteAsync` и игнорирует ответ. Файловая реализация пишет временный файл
рядом с целевым и переименовывает его поверх, поэтому читатель никогда не видит половину документа; на Unix
файл получает режим `0600`. Отказ создания или переименования — это `false` у `TryWriteAsync`. Веб-реализация
держит те же документы в `localStorage`; заполненная квота или приватное окно там тоже дают `false`, поэтому
настройка, записанная на десктопе, имеет ту же форму на странице.

### Папки приложения

Каждая папка, которую создаёт Keel, начинается с имени приложения, поэтому два приложения на Keel на одной
машине не делят настройки, позиции окон и кэш. Имя задаётся один раз, любой из двух форм запуска:

```csharp
services.AddKeelAvalonia(options => options.ApplicationName = "Knot");

// Когда типы приходят из сгенерированной регистрации:
services.ConfigureKeel(options => options.ApplicationName = "Knot");
```

Имя — это имя папки: непустое, без пробелов по краям, без разделителей пути и без символов
`< > : " / \ | ? *` и управляющих символов. Значение, нарушающее правило, вызывает
`ArgumentException` при заполнении опций: опечатка обнаруживается при запуске, а не посреди записи.

Если `ApplicationName` не задано, Keel берёт имя сборки точки входа
(`Assembly.GetEntryAssembly()?.GetName().Name`), а при пустом ответе — `"Keel"`: у тестового хоста,
контейнера или trimmed-сборки одним файлом имени может не быть. Умолчание — именно имя сборки, а не
фиксированное `"Keel"`: приложение, назвавшее свою сборку, получает свои папки без единой строки кода
запуска, а приложение с тем же именем сборки, что и другое, всё равно разводится этой опцией.

| Что | Корень | Путь |
|---|---|---|
| Настройки и секреты | `ApplicationData` | `<каталог приложения>/<имя приложения>/` |
| Позиции окон | `ApplicationData` | `<каталог приложения>/<имя приложения>/window-placements.json` |
| Кэш медиа | `LocalApplicationData` | `<локальные данные приложения>/<имя приложения>/media-cache/` |
| Временные файлы | временный каталог | `<temp>/<имя приложения>/Temporary/` |

Кэш медиа лежит в локальном каталоге, а не в roaming-профиле: профиль копировал бы его при каждом входе, а
байты можно скачать заново. Пустой ответ платформы откатывается во временный каталог, а не в запись рядом
с бинарником.

Стандартные фабрики принимают имя явно, когда приложение строит путь само:
`FileAppStorage.CreateDefault("Knot")`, `FileMediaBlobStore.CreateDefault("Knot")` и
`JsonWindowPlacementStore.CreateDefault("Knot")`. Конструктор с явными папками или путём к файлу принимает
те же аргументы.

Keel не читает `%APPDATA%\Keel` и `%LOCALAPPDATA%\Keel`: папки приложения начинаются пустыми, настройки
берут значения по умолчанию, а кэш медиа скачивается заново. Молчаливый перенос пользовательских файлов был
бы хуже потерянного кэша.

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

Версия хранилища — это версия формы: поднимите её, когда меняется настройка, и документы с другой версией
схемы будут прочитаны как отсутствующие, а не как наполовину верные. Позиции окон — не настройка этого хранилища: у них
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
            // Эта платформа не умеет защищать значение; держим его в памяти и спросим снова в следующий раз.
            return;
        }

        var token = await api.SignInAsync(login, password, cancellationToken);
        await secrets.SetAsync("session", token, cancellationToken);
    }
}
```

Члены отвечают одинаково на всех платформах: отсутствующее значение — `null`, битые данные и отказ платформы
— тоже `null`, и бросают только отменённый вызов и неверный ключ. Платформа без механизма объявляет
`IsSupported = false` и ничего не хранит, поэтому приложение не ломается от отсутствия защищённого
хранилища. `TrySetAsync` сообщает, действительно ли секрет сохранён — платформа без механизма, протектор,
ответивший `null`, и платформа, отказавшая в записи, отвечают `false`:

```csharp
var kept = await secrets.TrySetAsync("session", token, cancellationToken);

if (!kept)
{
    // При следующем запуске токена не будет: лучше сказать об этом, чем обещать запомненную сессию.
    Status = "На этом устройстве сессию нельзя запомнить.";
}
```

`SetAsync` делегирует в `TrySetAsync` и игнорирует ответ. Это не системные настройки платформы
(`NSUserDefaults`, `Preferences`) и не универсальное хранилище «ключ-значение»: настройкам место в
`ISettingsStore`.

У страницы есть ещё одно условие: `crypto.subtle` существует только в защищённом контексте, поэтому у страницы,
отданной по `http://` с адреса, отличного от `localhost`, WebCrypto нет. `WebCryptoSecretProtector.IsSupported`
спрашивает страницу и до готовности моста отвечает `false`: в небезопасном контексте защищённого хранилища нет,
и `TrySetAsync` сообщает, что значение не сохранено, вместо обещания токена, которого не будет при следующем
запуске.

| Платформа | Механизм | Где лежит значение | Ограничение |
|---|---|---|---|
| Windows | DPAPI, `CurrentUser` | файл в `<каталог приложения>/<имя приложения>/secrets` | данные другой учётной записи или машины не читаются |
| macOS | Keychain, generic password | связка ключей входа, по элементу на ключ | заблокированная связка читается как отсутствие |
| Linux | без шифрования | файл в `<каталог приложения>/<имя приложения>/secrets` с режимом `0600` | образ диска, root-шелл или резервная копия домашнего каталога содержат секрет |
| Android | Keystore, AES-GCM | приватный каталог приложения | удалённая пользователем запись Keystore теряет значение |
| iOS | Keychain, generic password | связка ключей | заблокированное устройство читается как отсутствие |
| Веб | WebCrypto, AES-GCM | `localStorage`; неизвлекаемый ключ в IndexedDB | скрипт того же origin владеет ключом; копия хранилища без базы браузера не открывает ничего |

`AddKeelAvalonia`, `AddKeelAndroid`, `AddKeelIos` и `AddKeelWeb` регистрируют хранилище платформы. Механизмы,
которые шифруют байты, — это реализации `ISecretProtector` поверх `ProtectedSecretStore`; обе реализации на
Keychain реализуют `ISecureStore` напрямую, потому что значение хранит сама система. Платформа, которой нужен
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
| `IsSupported` | хранит ли платформа байты вообще; `false` на странице и в одном ядре без платформенного пакета |
| `GetAsync` | байты ключа или `null`, если записи нет либо её нельзя прочитать |
| `SetAsync` | заменяет текущую запись; пустой ключ и пустые байты игнорируются |
| `TryWriteAsync` | кладёт байты и отвечает, сохранились ли они; `false`, если ничего не сохранено |
| `RemoveAsync`, `ClearAsync` | удаляют одну запись или все |
| `GetSizeAsync` | занятые байты; ответ берётся из индекса, файлы не читаются |

Ядро регистрирует `NoopMediaBlobStore`, поэтому порт есть на каждой платформе. `AddKeelAvalonia` ставит на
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
  также `*.tmp`-файл старше часа: свежий принадлежит записи, которая вот-вот переименуется.
* **Одна операция на ключ.** Одновременные чтения и одновременные записи одного ключа делят одну операцию
  с диском: второй вызывающий ждёт ту же задачу. Повторная запись ключа, который уже пишется, отбрасывается: это
  то же медиа.
* **Исключений нет.** Отсутствующая, доступная только на чтение или недоступная для записи папка
  означает лишь, что байты скачаются заново. Отмена останавливает ожидание вызывающего, а не общую
  операцию.
* **Что не кэшируется.** Хранится ровно то, что передало приложение. Шифрованные и секретные файлы,
  одноразовые ответы служб и всё, что сервер помечает как приватное, сюда не попадают: выбор за
  приложением, своей политики у кэша нет.

У страницы нет файловой системы: `AddKeelWeb` оставляет в контейнере `NoopMediaBlobStore`, поэтому
`IsSupported` равно `false`, чтение отвечает `null`, а запись — `false`. Это нормальный ответ, а не ошибка:
передавайте порт через конструктор и проверяйте флаг, а не спрашивайте контейнер через `GetService`:

```csharp
if (!blobs.IsSupported || !await blobs.TryWriteAsync(key, bytes, token))
{
    // ничего не сохранено: следующий запуск скачает заново
}
```

Кэш, который приложение зарегистрировало до или после `AddKeelWeb` (например, на IndexedDB), остаётся:
платформа заменяет только регистрацию самого Keel, но не регистрацию приложения.

## Оверлеи

Оверлей — модель, которая рисуется поверх содержимого `OverlayHost`, панели в корне окна или единственного
представления. Тот же
экземпляр может быть слоем во весь экран и окошком в углу; `Update` переносит его без пересоздания
представления:

```xml
<keel:OverlayHost>
    <Grid> обычное содержимое приложения </Grid>
</keel:OverlayHost>
```

```csharp
// Слой на весь экран: учитывает изменение размера и «вырез» камеры
await overlays.ShowAsync<CallViewModel, object>(call, new OverlayOptions { Placement = OverlayPlacement.Fill });

// Тот же экземпляр и то же представление — как перетаскиваемое окошко в углу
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
прозрачная, чтобы Keel не навязывал цвет:

```xml
<views:ApplicationRoot Content="{Binding Current}" Backdrop="#66000000" />
```

Хостов может быть несколько: экран со своим `OverlayHost` рисует оверлеи, пока он в визуальном дереве, а когда он
уходит, сервис возвращается к корневому хосту, и оверлей, открытый позже, попадает туда.

| Параметр | Смысл |
|---|---|
| `Placement` | `Fill`, `Center`, `Bottom`, `Left`, `Right` и четыре угла |
| `Inset` | отступ от края для углов, по умолчанию 12 |
| `Draggable` | перетаскивание мышью или пальцем с прижатием к ближайшему углу |
| `TopMost` | рисуется выше оверлеев, открытых позже |
| `IgnoreSafeArea` | по умолчанию «вырез» и системные панели учитываются |
| `Modal`, `CloseOnEscape`, `CloseOnClickOutside` | как закрывается и перекрывает ли ввод |
| `Update` | новые параметры открытого оверлея без пересоздания представления |
| `CloseTop` | закрывает верхний оверлей |

Системный picture-in-picture — надстройка: `IPictureInPictureHost` с `IsSupported`, `TryEnter`, `Exit`.
На десктопе зарегистрирована заглушка, которая возвращает `false`; `Keel.Avalonia.Android` и
`Keel.Avalonia.iOS` подменяют её настоящей реализацией. Оверлей в углу работает везде, поэтому код
приложения один, а систему оно спрашивает только при `IsSupported`.

## Уведомления

Системное уведомление — сообщение, которое пользователь видит, когда приложение свёрнуто; нажатие
возвращает в приложение полезную нагрузку:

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

Полезная нагрузка — произвольная строка приложения, фреймворк её не разбирает. Обычная связка: положить в `Payload` маршрут и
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

При запросе нескольких флагов возвращается худший ответ — выданный микрофон не искупает отказанную камеру —
и останавливается на `PermanentlyDenied` и `NotSupported`: хуже них результат не будет.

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

`INotificationService.RequestPermissionAsync` задаёт тот же вопрос только об уведомлениях и возвращает
`bool`. Ответы не могут разойтись — оба ведут к одной настройке системы.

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
приложение завершается на первом запросе. Отказ на этой платформе — всегда `PermanentlyDenied`.

**Веб.** Уведомления спрашиваются через Permissions API страницы: состояние `denied` — это
`PermanentlyDenied`, потому что браузер покажет диалог снова только после того, как пользователь изменит
настройку сайта. Камера и микрофон — `NotSupported`: диалог появляется во время `getUserMedia`, и его ответ —
это поток или исключение того же вызова.

Разрешение — не объявление: `ICapabilityService` может не объявлять камеру вовсе, а
`RequestAsync(Capability.Camera)` всё равно спросит пользователя, потому что вопрос о железе, а не о контроле
Keel.

### Расширенные уведомления на Android

Порт ядра несёт заголовок, текст, полезную нагрузку и флаг тишины — и больше ничего, потому что на каждой
платформе он должен значить одно и то же. Каналы, кнопки, ответ из шторки, аватар, группировка, полоса
прогресса и уведомление на весь экран — модель Android, поэтому они живут в `Keel.Notifications.Android` и
ничего не стоят приложению, которое их не использует:

* порта ядра хватает на «показать сообщение и вернуть пользователя»: сообщение чата, докачанный файл,
  напоминание;
* пакет нужен, когда уведомление — переписка (`MessagingStyle`), когда в нём есть кнопки, нажимаемые без открытия
  приложения, поле ответа в шторке, полоса прогресса, группа или уведомление звонка на весь экран.

Пакет регистрируется рядом с проектом Android, с тем же экземпляром activity:

```csharp
protected override void ConfigureServices(IServiceCollection services)
{
    services.AddKeelAndroid(MainActivity.Current!);
    services.AddKeelRichNotifications(MainActivity.Current!);
}
```

Регистрация `IRichNotificationService`, сделанная приложением, побеждает независимо от порядка вызова — как и
у любого порта Keel.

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

Нажатие на уведомление обрабатывается так же, как у простого: intent несёт extras, которые читает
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
* группировка сводит уведомления вместе, но сводное уведомление с тем же `GroupKey` приложение показывает
  само: пакет его не придумывает.

Нажатие приходит в activity, поэтому пробрасывайте его из `OnCreate` и `OnNewIntent` рядом с нажатием ядра:

```csharp
_rich = services.GetService(typeof(IRichNotificationService)) as AndroidRichNotificationService;
_notifications?.HandleIntent(Intent);   // активация: TakeActivation и Activated
_rich?.HandleIntent(Intent);            // кнопка богатого уведомления: ActionInvoked
```

**Проверка на устройстве.** Шаги проверки по порядку:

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
`ICapabilityService` объявляет этот набор один раз на сборку — десктопная реализация включает ссылки, буфер
обмена и файловый диалог, — а `ApplicationRoot` его публикует, поэтому представление спрашивает о том, что у
него уже есть:

```xml
<Button Content="Поделиться" keel:VisibleWhen.Capability="Share" .../>
```

Часть, которой нужна возможность, никем не объявленная, остаётся скрытой — это лучше кнопки, которая ничего
не делает. Платформенная реализация подменяет службу своим набором, а разметка не меняется.

### Поделиться и фото

«Поделиться» передаёт текст, ссылку или файл другому приложению; фото приходит с камеры устройства. Оба порта
не несут платформенных типов, поэтому один и тот же экран работает на всех платформах:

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
                break;   // пользователь закрыл окно выбора: сообщать нечего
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
| `IShareService.IsSupported` | есть ли у платформы действие «поделиться» |
| `IShareService.ShareAsync` | делится; `Shared`, `Cancelled` или `Declined`, отказ не бросает исключение |
| `IPhotoService.IsSupported` | есть ли у платформы камера за портом |
| `IPhotoService.TakePhotoAsync` | снимок с типом содержимого или `null` при отмене и отказе |
| `ShareRequest` | `Text`, `Title`, `Link`, `File`; конструктору нужен хотя бы текст, ссылка или файл |
| `ShareFile` | `Name`, `ContentType`, `Bytes`; реализация копирует байты, папка не отдаётся |
| `PhotoResult` | `Bytes` и `ContentType` |

Элемент появляется ровно там, где платформа объявила возможность:

```xml
<Button Content="Поделиться" keel:VisibleWhen.Capability="Share" .../>
<Button Content="Снять фото" keel:VisibleWhen.Capability="TakePhoto" .../>
```

| Платформа | `Share` | `TakePhoto` |
|---|:-:|:-:|
| Десктоп (`AddKeelAvalonia`) | — | — |
| Android (`AddKeelAndroid`) | ✓ `ACTION_SEND` | ✓ `ACTION_IMAGE_CAPTURE` |
| iOS (`AddKeelIos`) | — | — |
| Веб (`AddKeelWeb`) | ✓ `navigator.share` в защищённом контексте | ✓ файловое поле с `capture` |

Ядро регистрирует `NoopShareService` и `NoopPhotoService`: `IsSupported` равно `false`, «поделиться» отвечает
`ShareResult.Declined`, снимок — `null`, поэтому десктопная сборка и проект без платформенного пакета
собираются и работают. `AddKeelAndroid` и `AddKeelWeb` ставят свои порты; регистрация приложения, сделанная
до или после вызова, побеждает.

**Android: манифест.** Отданный файл и снимок уходят в другое приложение, поэтому приложение объявляет
`FileProvider`; платформа пишет байты в `<cache>/keel/` и сама строит content-URI. Authority по умолчанию —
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

XML сопоставляет ту же папку кэша, что использует платформа; другая папка означает правку провайдера, XML и
authority вместе. Ответ камеры приходит в активити, поэтому передайте его рядом с ответом разрешений:

```csharp
protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
{
    base.OnActivityResult(requestCode, resultCode, data);

    _photo?.HandleResult(requestCode, resultCode, data);
}
```

`AndroidPhotoService.HandleResult` владеет диапазоном 0x4C00–0x4C3F, `AndroidPermissionService.HandleResult` —
0x4B60–0x4BFF, порт уведомлений — 0x4B4C, поэтому один ответ попадает ровно в один сервис. При нажатии «назад»
возвращается `null`, а `IsSupported` равно `false`, когда на устройстве нет камеры или в манифесте нет запроса.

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

Телефон приостанавливает процесс без видимого окна, поэтому звонку, синхронизации или отправке очереди сообщений
нужно попросить платформу не делать этого. Контракт — одна фраза: «не спи, пока идёт эта работа», — и о самой
работе он ничего не знает, поэтому один и тот же экран работает на всех платформах:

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
возвращает успех; `StopAsync` без запуска ничего не делает. Собственный `StopAsync` не поднимает событие `Stopped` —
вызывающий и так знает, — а приходит оно в UI-поток: сообщение платформы из другого потока маршалится через
`IUiDispatcher`, поэтому обработчик может менять модель представления напрямую. Платформа без UI в процессе — например,
служба Android без активности — получает события в потоке платформы через
`KeelOptions.RaisePortEventsOnUiThread = false`.

| Платформа | `IsSupported` | Что происходит |
|---|:-:|---|
| Десктоп (`AddKeelAvalonia`) | `false` | `NoopBackgroundSession`: видимое окно система не усыпляет |
| Веб (`AddKeelWeb`) | `false` | та же заглушка: вкладка живёт, пока открыта, а service worker — вне Keel |
| Android (`AddKeelAndroid`) | `true` | foreground-служба с постоянным уведомлением низкой важности |
| iOS | `false` | реализации нет: остаётся заглушка |

В ядре зарегистрирован `NoopBackgroundSession`; платформенный проект его подменяет, как и любой другой порт. Приложение со
своей реализацией регистрирует её само: после `AddKeel*` она всегда побеждает, а на Android
foreground-сессия — один из портов, которые платформенный проект заменяет, потому что служба построена
вокруг активности.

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

Правила foreground-служб меняются от версии Android к версии, и ответ «не сейчас» — не ошибка приложения:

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

Упавший запрос — запоздалый ответ на вопрос, есть ли сеть, а живой сокет может врать: Wi-Fi пропал, а
соединение ещё висит. `IConnectivityService` отвечает на вопрос до запроса и сообщает, когда ответ меняется:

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

Определение «онлайн» различается: платформы измеряют разные вещи.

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
платформы из другого потока маршалится через `IUiDispatcher`, поэтому обработчик может менять модель представления
напрямую. Платформа без UI в процессе сохраняет поток платформы через
`KeelOptions.RaisePortEventsOnUiThread = false`.

`AddKeelAvalonia` регистрирует реализацию десктопа, `AddKeelWeb` и `AddKeelAndroid` заменяют её своей; общее у
платформ — интерфейс, а не класс. Ядро без платформенного пакета регистрирует `NoopConnectivityService`: `IsSupported` = `false`, а
`IsOnline` остаётся `true`, чтобы экран, забывший про флаг, не заблокировал себя. Приложение с более надёжным
источником правды — например, проверкой здоровья своего API — регистрирует свой `IConnectivityService` до или
после `AddKeel*`.

## Контролы

| Контрол | Что делает |
|---|---|
| `ApplicationRoot` | корень приложения: экран, оверлеи, системный «назад», safe area |
| `BusyHost` | индикатор и панель ошибки поверх содержимого по `BusyState` |
| `AsyncContent` | занятость, ошибка и «пусто» в одном контроле по `BusyState` и `IsEmpty` |
| `PagedList` | список по `PagedSource` с подгрузкой, «пусто», занятостью и ошибкой |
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

`ApplicationRoot` — единственное место, где приложение задаёт разметку корня; приложению на
`ConfigurableApplication` больше ничего писать не нужно, а приложение со своим контейнером один раз вызывает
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

`Required` помечает подпись; контрол не обращается к рефлексии по атрибутам члена, потому что в урезанной
мобильной сборке рефлексия ненадёжна. Подпись и сообщение несут классы `keel-field-label` и `keel-field-error`,
поэтому внешний вид остаётся в стилях приложения. После неудачной отправки `Field.FocusFirstInvalid(form)`
переводит фокус в первую строку с сообщением и прокручивает её в видимую область.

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

<!-- Скринридер получает имя из модели: имя для строки, для поля ввода и для озвучки — одно -->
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

Одно представление, три формы. `ResponsiveContent` выбирает тело по ширине, в которую его уложили: compact до 600,
normal от 600 до 1024, wide от 1024.

```xml
<keel:ResponsiveContent>
    <keel:ResponsiveContent.CompactContent>
        <Grid> одна колонка </Grid>
    </keel:ResponsiveContent.CompactContent>
    <keel:ResponsiveContent.WideContent>
        <Grid> боковая панель, список и содержимое </Grid>
    </keel:ResponsiveContent.WideContent>
</keel:ResponsiveContent>
```

Класс без собственного тела использует следующее, более узкое, поэтому два тела закрывают три класса. Пороги лежат в
одном месте, поэтому все экраны переключаются на одной ширине; текущий класс доступен как `SizeClass`
для стиля или триггера. Тела меняются при изменении размера и повороте телефона без всякой обвязки.

Не каждая часть экрана должна измерять класс. `ApplicationRoot` публикует его вместе с ориентацией как
наследуемые attached-свойства `Adaptive`, поэтому стиль или поведение ниже читает одно значение:

```xml
<StackPanel Spacing="8" keel:VisibleWhen.Class="Wide"> боковая панель рядом с содержимым </StackPanel>
```

Часть с `VisibleWhen.Class` остаётся скрытой, пока хост показывает другой класс, поэтому одна разметка держит
вместе компактную, обычную и широкую части вместо обёртки на каждую форму.

Две панели одного экрана — это `MasterDetail`: рядом начиная с обычного класса, а ниже — одна деталь поверх
списка. `TryGoBack` сообщает, что деталь можно закрыть и вернуться к списку, — системный «назад» или экранная
стрелка вызывает его, и модель экрана сама снимает выбор, поэтому деталь с односторонней привязкой не
перезаписывается.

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
* Для долгой работы используйте `AsyncRelayCommand`, `BusyState.RunAsync` или `async`-метод с `await`. Не
  вызывайте `Task.Wait()` и `Task.Delay(...).Wait()`: они блокируют поток пула.

## Модули и привязка view

### Модули

Модуль владеет своими экранами, частями, диалогами и сервисами. Он не знает хост: `Configure` получает
builder и регистрирует только типы модуля.

```csharp
[assembly: KeelModule("Orders")]

[KeelModule("Orders", DependsOn = ["Core"])]
public sealed class OrdersModule : IKeelModule
{
    public void Configure(IKeelModuleBuilder builder) => builder
        .Services.AddSingleton<IOrdersService, OrdersService>()
        .Screen<OrdersViewModel>()
        .Screen<OrderViewModel>().Route("order")
        .Fragment<OrderTotalsFragment>()
        .MapGroup("admin", group => group
            .Screen<DashboardViewModel>("dashboard")
            .UseFilter<RequireAdmin>());
}
```

Генератор пишет `Keel.Generated.Orders.OrdersModuleExtensions.AddOrdersModule`, поэтому приложению достаточно
одной строки:

```csharp
services.AddOrdersModule();              // сгенерированная точка входа
// или без сгенерированного расширения:
services.AddKeelModule<OrdersModule>();
```

`AddOrdersModule` регистрирует сгенерированную регистрацию модуля и вызывает `Configure`. Повторный вызов
ничего не делает, зависимости из `DependsOn` настраиваются первыми, а отсутствующая зависимость, цикл или два
модуля с одним именем — ошибки запуска. У класса модуля должен быть конструктор без параметров: сервисы
регистрируются через `builder.Services`, потому что `Configure` выполняется до создания провайдера.

### Fluent-builder и группы экранов

Builder поддерживает цепочку вызовов: каждый метод возвращает тот же builder. `Screen<T>`, `Fragment<T>`,
`Dialog<T, TResult>` и `Overlay<T, TResult>` регистрируют тип; `Screen("key")` и `Fragment("key")` — пару,
объявленную через `[View(..., Key = "key")]` или `Bind`. `Route` меняет маршрут последнего экрана, а `MapGroup` добавляет
префикс к маршрутам своих экранов: `Screen<DashboardViewModel>("dashboard")` внутри `MapGroup("admin", ...)`
открывается как `admin/dashboard`.

### Фильтры навигации

Фильтр выполняется в UI-потоке до создания экрана. Он либо вызывает `next`, либо оставляет текущий экран и
стек без изменений:

```csharp
public sealed class RequireAdmin(ISession session) : IScreenFilter
{
    public Task InvokeAsync(ScreenContext context, ScreenNext next) =>
      session.IsAdmin ? next() : Task.CompletedTask;
}
```

`UseFilter<T>()` после `Screen<T>()` применяется к этому экрану; без предшествующего типизированного экрана —
ко всему модулю.
Фильтр группы действует на все маршруты под её префиксом. Сначала идут глобальные фильтры, затем фильтры
группы, затем фильтр экрана.

### Композиция таблиц

Приложение может сохранить собственную `Registration` и добавить любое число модулей. Сгенерированные
таблицы и таблицы модулей для маршрутов, диалогов, представлений и keyed-пар объединяются, а не затирают
друг друга: сначала спрашивается таблица приложения, затем таблицы модулей в обратном порядке регистрации.
Маршрут, объявленный двумя источниками, — ошибка запуска (`KEEL075`); цикл зависимостей, неизвестная
зависимость, дубль имени модуля и недопустимый конструктор модуля — `KEEL070`–`KEEL074`.

### Keyed-пары

Пару view-модель/представление можно назвать. `[View(typeof(BadgeView), Key = "badge")]` и
`Bind("badge", typeof(BadgeViewModel), typeof(BadgeView))` объявляют одну и ту же пару с ключом:

```xml
<keel:KeyContent Key="badge" />
```

`KeyContent` остаётся пассивным слотом: заполненный слот важнее, объявленная пара создаётся в scope экрана,
а неиспользуемый слот остаётся пустым без ошибки. `KeyContent` не становится `ContentControl` и не создаёт
keyed `DataTemplate`.

### BindByName

`BindByName<TViewModel>()` использует сгенерированную конвенцию `XViewModel -> XView`;
`BindByName<TViewModel, TView>()` задаёт явную пару; `BindByName("App.ViewModels.HomeViewModel")` находит пару
по сгенерированной таблице имён. Явные `Bind` и `BindByName<T, TView>` важнее `[View]`, а `[View]` важнее
конвенции. Повторная привязка одного типа без замены — ошибка. Все таблицы — сгенерированные `switch`, поэтому
путь представления не использует рефлексию и переживает trimming.

## Внедрение зависимостей

`Microsoft.Extensions.DependencyInjection` — корень композиции:

* `ConfigureServices(IServiceCollection)` в `ConfigurableApplication` — ваши регистрации; они выполняются
  до сборки провайдера.
* **Регистрация приложения всегда побеждает — до или после `AddKeel*`.** Платформа заменяет только
  дескрипторы, которые зарегистрировал сам Keel; если приложение регистрирует порт несколько раз,
  действует обычное правило контейнера — побеждает последняя регистрация.
* Провайдер собирается с `ValidateOnBuild`: отсутствующая зависимость обнаруживается при запуске, а не на
  первом переходе.
* `AppContainer` — обычный `IServiceProvider`; изучать API контейнера не нужно.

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

Три порта — исключение: платформенный проект заменяет их, даже если приложение зарегистрировало свою
реализацию, потому что весь проект построен вокруг того же объекта и подмена оставила бы его несогласованным:

| Порт | Платформа, которая заменяет | Почему |
|---|---|---|
| `IPictureInPictureHost` | `AddKeelAndroid`, `AddKeelIos` | привязан к активности или к слою плеера вызова |
| `INotificationService` | `AddKeelAndroid`, `AddKeelIos` | ставит делегат, принимающий нажатие, и служба разрешений строится поверх этого экземпляра |
| `IBackgroundSession` | `AddKeelAndroid` | foreground-служба владеет уведомлением и активностью |

Регистрация, которую приложение делает **после** вызова, всё равно оказывается последним дескриптором типа
сервиса и побеждает по обычному правилу контейнера: платформенный проект заменяет только то, что находит при запуске.

Остальные порты живут по правилу выше: `IDialogHost`, `IUiDispatcher`, `IWindowService`,
`IWindowPlacementStore`, `ICapabilityService`, `IPermissionService`, `IConnectivityService`, `ISecureStore`,
`IMediaBlobStore`, `IAppStorage`, `ISettingsStore`, `IShareService`, `IPhotoService` и `IWebStorage`. Та же
политика доступна стороннему платформенному проекту — `KeelDefaults.ReplaceKeelDefault`/`ForceKeelDefault`;
`IKeelDefault` помечает реализации, которые поставляет сам Keel.

Типы экранов берут регистрацию, которую генератор написал на этапе компиляции, — без рефлексии, поэтому
trimming и NativeAOT видят каждую модель:

```csharp
protected override IKeelRegistration? Registration => Keel.Generated.KeelRegistration.Instance;

// Плагины, которых компилятор не видит, сканируются дополнительно
protected override Assembly[] PluginAssemblies => [typeof(FeatureModule).Assembly];
```

Без этой строки работает сканирование сборок: точка входа плюс загруженные сборки, которые ссылаются на
Keel. `ForceLoadAssemblies()` нужен, только если модели лежат в сборке, которая ещё не
загружена.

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
маршалятся в UI-поток, поэтому обработчик может менять модель представления напрямую. Укажите `false` для платформы, у
которой в процессе нет UI и нужен поток платформы, — например, для службы Android без активности.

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

Ядро совместимо с AOT: `[Observable]`, `[Command]`, `[DependsOn]`, `[View]`, `[DesignData]`, а
также `[Accessible]`, `[Route]` и `[Dialog]` работают на компиляции, план проверки формы генерируется как
делегаты и экземпляры атрибутов, таблицы маршрутов и диалогов — `switch` по литералам, таблица представлений сравнивает значения `Type`. Слабые подписки шины
используют `MethodInfo.CreateDelegate`, когда динамический код недоступен. Генератор
пишет `DynamicDependency` для каждого типа с `[View]`, поэтому триммингованная сборка сохраняет конструкторы,
которыми фабрика создаёт представления. Единственное место в рабочем пути, где фреймворк использует рефлексию по чужим типам, —
сканирование сборок в `AddKeel`; приложение с триммингом использует регистрацию генератора и держит модели
укоренёнными.

Обе сборки помечены как совместимые с триммингом и AOT, анализаторы запускаются на каждой сборке.
Единственное исключение — `EventToCommand` и `EventTrigger`: событие известно только из XAML, поэтому его имя
ищется рефлексией, и поиск объявляет это требование. В рантайме ничего не конструируется — форвардер обычный
объект, — поэтому оба работают в триммингованном и NativeAOT приложении; если тримминг выбросил событие,
подписка падает с сообщением, где названы тип и событие. Обработчик должен иметь форму `(sender, args)` с
аргументами, производными от `EventArgs`, — так устроено любое событие Avalonia.

## Android и iOS

Мобильное приложение — то же приложение Keel на другом жизненном цикле: модели, навигация, части, оверлеи и
валидация не меняются, меняются вход и то, чего на телефоне нет.

### Вход

На телефоне приложение стартует через `AndroidApp`/`iOSApp`, которые запускают Avalonia с обычным
`ConfigurableApplication`:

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

`App` отличается от десктопного только жизненным циклом и регистрацией портов:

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
заменяются, даже если приложение зарегистрировало свои: платформенный проект построен вокруг активности и того же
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
* оверлеи — `IOverlayService` и `OverlayOptions` работают так же, как на десктопе; safe area учитывается по умолчанию;
* системный «назад» — жест и кнопка — идёт в `BackRequestHandler`: сначала закрывается верхний оверлей, затем
  вложенный стек, затем корневой;
* PiP — `IPictureInPictureHost.TryEnter(viewModel)`, при `IsSupported`;
* уведомления — `INotificationService`, см. раздел «Уведомления»;
* расширенные уведомления — `IRichNotificationService` поверх `NotificationCompat`, см. «Расширенные уведомления на Android»;
* разрешения — `IPermissionService` для камеры, микрофона и уведомлений, см. подраздел «Разрешения»;
* поделиться и фото — `IShareService` поверх `ACTION_SEND` и `IPhotoService` поверх
  `ACTION_IMAGE_CAPTURE`, см. «Поделиться и фото»;
* фоновая работа — `IBackgroundSession` поверх foreground-службы; манифест объявляет службу и её
  тип, см. раздел «Фоновая сессия»;
* сеть — `IConnectivityService` поверх `ConnectivityManager` с `NET_CAPABILITY_VALIDATED`, см. раздел
  «Состояние сети».

### Что умеет приложение

Набор — свойство платформенного проекта, а не представления: `ICapabilityService` отвечает, что умеет эта сборка, а `ApplicationRoot`
публикует набор в `keel:VisibleWhen.Capability`. Кнопка, чью возможность никто не объявил, остаётся скрытой,
поэтому платформенный проект объявляет только то, что действительно делает:

| Платформа | `OpenLink` | `Share` | `Clipboard` | `Notifications` | `PickFiles` | `TakePhoto` |
|---|:-:|:-:|:-:|:-:|:-:|:-:|
| Десктоп (`AddKeelAvalonia`) | ✓ | — | ✓ | — | ✓ | — |
| Android (`AddKeelAndroid`) | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| Веб (`AddKeelWeb`) | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |

`AndroidCapabilities` наследует `MobileCapabilities` и берёт каждый флаг из порта, зарегистрированного в
контейнере, — `INotificationService.IsSupported`, `IShareService.IsSupported` и `IPhotoService.IsSupported`, —
поэтому `VisibleWhen.Capability="Notifications"`, `"Share"` и `"TakePhoto"` не могут разойтись с телефоном.
Устройство без камеры или манифест без запроса камеры не объявляет `TakePhoto`, и кнопка остаётся скрытой,
а не делает ничего. Платформа iOS держит десктопный набор: порт уведомлений у неё есть, объявлений
возможностей ещё нет.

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

Приложение в браузере — то же приложение Keel на браузерном жизненном цикле: модели, навигация, части, оверлеи и
валидация не меняются; меняются точка входа, корень и порты.

### Вход

Веб-проект использует `Microsoft.NET.Sdk.WebAssembly` с целевой платформой `net10.0-browser`:

```csharp
internal static class Program
{
    private static Task Main(string[] args) => AppBuilder.Configure<App>()
      .WithInterFont()
      .StartBrowserAppAsync("out");
}
```

`App` — обычный `ConfigurableApplication`; отличаются только регистрация портов и жизненный цикл:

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

Тот же `ApplicationRoot`, что на десктопе и на телефоне: экран, оверлеи, системный «назад» и safe area. Единое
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

Модуль моста скомпилирован в пакет и импортируется как `data:`-URL: проекту не нужен файл рядом с `index.html`,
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

* `samples/AvaloniaApp` — демонстрационное приложение: боковая панель из четырнадцати разделов, светлая и
  тёмная темы
  и переключатель русского и английского, один экран на группу возможностей — capabilities, формы с `Field`,
  лента с `LatestOperation`, команды, шина сообщений, список и деталь с частями, оверлеи, диалоги и окна,
  уведомления, адаптивная раскладка и галерея кода с номерами строк и подсветкой, которая следует за темой.
  Переключатель над кнопкой темы меняет язык всего демо: разметка читает тексты из ресурсов и меняется
  сразу, а открытый раздел открывается заново, чтобы строки, собранные моделью экрана, появились сразу на
  новом языке. Каждый раздел — `[Route]`, поэтому `AvaloniaApp --smoke=feed` открывает его сразу, а
  `--smoke` — первый.
* `samples/AvaloniaMobile` — проект Android на тех же контролах: `ApplicationRoot`, диалог оверлеем,
  уведомление и PiP. В решение не входит, чтобы сборка десктопа не требовала Android SDK.
* `samples/AvaloniaWeb` — та же галерея в проекте на WebAssembly: экраны и модели десктопного демо
  компилируются из его файлов, поэтому изменение доходит до обоих проектов, плюс свой раздел — порты страницы.
  `dotnet run --project samples/AvaloniaWeb` запускает её, а `?smoke=web` открывает веб-раздел сразу.

```bash
dotnet build
dotnet test tests/Keel.Tests/Keel.Tests.csproj                        # ядро, любая ОС
dotnet test tests/Keel.Avalonia.Tests/Keel.Avalonia.Tests.csproj      # Avalonia без окна, любая ОС
dotnet test tests/Keel.Generators.Tests/Keel.Generators.Tests.csproj  # генераторы ядра
dotnet test tests/Keel.Avalonia.Generators.Tests/Keel.Avalonia.Generators.Tests.csproj
```

Мобильный проект собирается отдельно — ему нужны рабочая нагрузка `android` и Android SDK с платформой,
которую ожидает рабочая нагрузка (`ANDROID_HOME`):

```bash
dotnet build samples/AvaloniaMobile/AvaloniaMobile.csproj -c Release
# пакет ложится в bin/Release/net10.0-android/com.example.keelmobile-Signed.apk
```

Пакет расширенных уведомлений компилируется только под Android, поэтому и собирается отдельно, как мобильный
проект: в решение он не входит, чтобы сборка десктопа не требовала Android SDK, а `scripts/pack.sh` упаковывает
и проверяет его вместе с семейством. Его XML-документация проверяется компилятором.

Для сборки и упаковки веб-проекта `wasm-tools` не нужен; он нужен только для публикации с native/AOT-ассетами.
Обычная публикация:

```bash
dotnet publish samples/AvaloniaWeb/AvaloniaWeb.csproj -c Release
# приложение ложится в bin/Release/net10.0-browser/publish/wwwroot
```

## Лицензия

MIT — см. [LICENSE](LICENSE).
