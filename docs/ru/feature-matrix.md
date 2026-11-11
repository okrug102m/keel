# Матрица фич

[English](../en/feature-matrix.md) · **Русский**

Обозначения: ✅ есть и показано в примерах; ➖ не применимо к платформе.

## Ядро (`Keel`)

| Фича | Статус | Где показано | Доки |
|---|---|---|---|
| `[Observable]` partial-свойство и поле | ✅ | обе галереи, `TestData`, диалоги | [Ядро](core.md) |
| `[NotifyPropertyChangedFor]` | ✅ | галерея `Count` | [Ядро](core.md) |
| `[NotifyCanExecuteChangedFor]` | ✅ | галерея `Count → SaveCommand` | [Ядро](core.md) |
| `[RelayCommand]` без параметра | ✅ | галереи | [Ядро](core.md) |
| `[RelayCommand]` с параметром | ✅ | галерея `AddFiles` | [Ядро](core.md) |
| `[RelayCommand]` с `Task`/`ValueTask` и отменой | ✅ | галерея `SaveAsync` | [Ядро](core.md) |
| `IncludeCancelCommand` | ✅ | галерея `SaveCancelCommand` | [Ядро](core.md) |
| `CanExecute` у сгенерированной команды | ✅ | галерея `SaveCommand` | [Ядро](core.md) |
| Состояние и отмена `AsyncRelayCommand` | ✅ | busy-состояние галереи | [Ядро](core.md) |
| `BindableBase` / `ViewModel` / `Fragment` | ✅ | все экраны | [Ядро](core.md) |
| `ValidatableBase` + data annotations | ✅ | галерея `Form`; `ValidateAllProperties` в доках | [Ядро](core.md) |
| `ObservableRangeCollection` | ✅ | галерея `Items` (`AddRange`); остальные методы в доках | [Ядро](core.md) |
| `ObservableDictionary` | ✅ | keyed-слоты фрагментов | [Ядро](core.md) |
| `BusyState` | ✅ | галерея `Busy` (`IsBusy`, `RunAsync`); `Error`/`Exception` в доках | [Ядро](core.md) |
| `Debouncer` | ✅ | галерея `Query` | [Ядро](core.md) |
| `Throttler` | ✅ | галерея `RefreshCommand` | [Ядро](core.md) |
| `DisposableBag` | ✅ | подписки галереи | [Ядро](core.md) |
| `IUiDispatcher` | ✅ | регистрация платформы; `Keel.Testing` в репозитории | [Тесты](testing-packaging.md) |
| Стек навигации, `saveHistory`, `Back` | ✅ | title → галерея → back | [Навигация](navigation-fragments.md) |
| Параметр и результат навигации | ✅ | title ↔ галерея | [Навигация](navigation-fragments.md) |
| Async-lifecycle и `LifetimeToken` | ✅ | галерея `SaveAsync` | [Навигация](navigation-fragments.md) |
| Pause/resume до фрагментов | ✅ | фрагменты встают с экраном | [Навигация](navigation-fragments.md) |
| Typed-фрагменты | ✅ | галерея `TypeContent` | [Фрагменты](navigation-fragments.md) |
| Keyed-фрагменты | ✅ | галерея `KeyContent` | [Фрагменты](navigation-fragments.md) |
| Messenger: weak/strong/async/filter/UI dispatch | ✅ | подписки галереи; error policy в доках | [События](messaging-dialogs-windows.md) |
| Messenger request/response | ✅ | галерея `RequestCommand` | [События](messaging-dialogs-windows.md) |
| Диалоги с типизированным результатом | ✅ | обе галереи | [Диалоги](messaging-dialogs-windows.md) |
| Окна через `IWindowService` | ✅ | галерея `OpenWindowCommand` | [Окна](messaging-dialogs-windows.md) |
| Связывание View и ViewModel по `[View]` и соглашению | ✅ | все экраны | [Платформы](platforms.md) |
| Сканирование сборок | ✅ | `AddKeelWpf`/`AddKeelAvalonia` | [Начало](getting-started.md) |
| Trimming/AOT-аннотации | ✅ | сборка ядра | [Платформы](platforms.md) |

## Платформенный слой (`Keel.Wpf`, `Keel.Avalonia`)

| Фича | WPF | Avalonia | Где показано | Доки |
|---|---|---|---|---|
| `ConfigurableApplication` | ✅ | ✅ | оба приложения | [Начало](getting-started.md) |
| `AddKeelWpf()` / `AddKeelAvalonia()` | ✅ | ✅ | оба приложения | [Начало](getting-started.md) |
| `UseKeelDataTemplates()` | ✅ | ✅ | оба приложения | [Начало](getting-started.md) |
| `TypeContent`, `KeyContent` | ✅ | ✅ | обе галереи | [Фрагменты](navigation-fragments.md) |
| `FallbackView`, `WindowView`, `ViewModelTemplateSelector` | ✅ | ✅ | view factory | [Платформы](platforms.md) |
| `InverseBool`, `NullToBool`, `StringEmptyToBool`, `EnumToBool`, `Compare`, `ByteSize` | ✅ | ✅ | обе галереи | [Конвертеры](behaviors-triggers-converters.md) |
| `BoolToVisibility`, `NullToVisibility` | ✅ (`Visibility`) | ✅ (`bool`) | обе галереи | [Конвертеры](behaviors-triggers-converters.md) |
| `EventToCommand` | ✅ | ✅ | обе галереи | [Behaviors](behaviors-triggers-converters.md) |
| `KeyBinding` | ✅ | ✅ | обе галереи (`Ctrl+S`) | [Behaviors](behaviors-triggers-converters.md) |
| `Focus`, `SelectAllOnFocus` | ✅ | ✅ | обе галереи | [Behaviors](behaviors-triggers-converters.md) |
| `ScrollToEnd` | ✅ | ✅ | обе галереи (`ListBox`) | [Behaviors](behaviors-triggers-converters.md) |
| `EnterKeyCommand`, `DoubleClickCommand`, `LongPressCommand` | ✅ | ✅ | обе галереи | [Behaviors](behaviors-triggers-converters.md) |
| `DropFilesCommand` | ✅ | ✅ | обе галереи | [Behaviors](behaviors-triggers-converters.md) |
| `PasswordBoxBinding` | ✅ | ➖ | WPF-галерея | [Платформы](platforms.md) |
| `When`, `DataTrigger`, `MultiDataTrigger`, `PropertyTrigger`, `EventTrigger` | ✅ | ✅ | обе галереи | [Триггеры](behaviors-triggers-converters.md) |
| `ConditionalStyle` | ✅ | ✅ | в доках; в галерее триггеры используют обычные стили | [Триггеры](behaviors-triggers-converters.md) |
| `[DependencyProperty]`, `[AttachedProperty]` | ✅ | ➖ | `ScoreBadge` | [Платформы](platforms.md) |
| `[StyledProperty]`, `[DirectProperty]`, `[AttachedProperty]` | ➖ | ✅ | `ScoreControl` | [Платформы](platforms.md) |

## Тесты и упаковка

| Фича | Статус | Доки |
|---|---|---|
| `Keel.Testing`: dispatcher, dialog host, navigation recorder (проект репозитория, не пакет) | ✅ | [Тесты](testing-packaging.md) |
| Тесты ядра, Avalonia, WPF, паритета и генераторов | ✅ | [Тесты](testing-packaging.md) |
| `--smoke` у обоих примеров | ✅ | [Тесты](testing-packaging.md) |
| `scripts/pack.sh` и `build/pack.ps1` | ✅ | [Упаковка](testing-packaging.md) |
| Проверка содержимого NuGet (генераторы, README, иконка, XML-доки) | ✅ | [Упаковка](testing-packaging.md) |
| Публикация обоих пакетов в NuGet-реестр Forgejo по тегу `v*` | ✅ | [Публикация](testing-packaging.md) |
| CI на Linux и Windows | ✅ | [Упаковка](testing-packaging.md) |
