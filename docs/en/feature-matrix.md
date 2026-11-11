# Feature matrix

**English** · [Русский](../ru/feature-matrix.md)

Legend: ✅ available and demonstrated by the samples; ➖ not applicable to the platform.

## Core (`Keel`)

| Feature | Status | Where it is demonstrated | Docs |
|---|---|---|---|
| `[Observable]` partial property and field | ✅ | both galleries, `TestData`, dialogs | [Core](core.md) |
| `[NotifyPropertyChangedFor]` | ✅ | gallery `Count` | [Core](core.md) |
| `[NotifyCanExecuteChangedFor]` | ✅ | gallery `Count → SaveCommand` | [Core](core.md) |
| `[RelayCommand]` without a parameter | ✅ | galleries | [Core](core.md) |
| `[RelayCommand]` with a parameter | ✅ | gallery `AddFiles` | [Core](core.md) |
| `[RelayCommand]` with `Task`/`ValueTask` and cancellation | ✅ | gallery `SaveAsync` | [Core](core.md) |
| `IncludeCancelCommand` | ✅ | gallery `SaveCancelCommand` | [Core](core.md) |
| `CanExecute` on a generated command | ✅ | gallery `SaveCommand` | [Core](core.md) |
| `AsyncRelayCommand` state and cancel | ✅ | gallery busy state | [Core](core.md) |
| `BindableBase` / `ViewModel` / `Fragment` | ✅ | all screens | [Core](core.md) |
| `ValidatableBase` + data annotations | ✅ | gallery `Form`; `ValidateAllProperties` in docs | [Core](core.md) |
| `ObservableRangeCollection` | ✅ | gallery `Items` (`AddRange`); other methods in docs | [Core](core.md) |
| `ObservableDictionary` | ✅ | keyed fragment slots | [Core](core.md) |
| `BusyState` | ✅ | gallery `Busy` (`IsBusy`, `RunAsync`); `Error`/`Exception` in docs | [Core](core.md) |
| `Debouncer` | ✅ | gallery `Query` | [Core](core.md) |
| `Throttler` | ✅ | gallery `RefreshCommand` | [Core](core.md) |
| `DisposableBag` | ✅ | gallery subscriptions | [Core](core.md) |
| `IUiDispatcher` | ✅ | platform registration; `Keel.Testing` in the repository | [Testing](testing-packaging.md) |
| Navigation stack, `saveHistory`, `Back` | ✅ | title → gallery → back | [Navigation](navigation-fragments.md) |
| Navigation parameter and result | ✅ | title ↔ gallery | [Navigation](navigation-fragments.md) |
| Async lifecycle hooks and `LifetimeToken` | ✅ | gallery `SaveAsync` | [Navigation](navigation-fragments.md) |
| Pause/resume propagation | ✅ | fragments pause with the screen | [Navigation](navigation-fragments.md) |
| Typed fragments | ✅ | gallery `TypeContent` | [Fragments](navigation-fragments.md) |
| Keyed fragments | ✅ | gallery `KeyContent` | [Fragments](navigation-fragments.md) |
| Messenger: weak/strong/async/filter/UI dispatch | ✅ | gallery subscriptions; error policy in docs | [Messaging](messaging-dialogs-windows.md) |
| Messenger request/response | ✅ | gallery `RequestCommand` | [Messaging](messaging-dialogs-windows.md) |
| Dialogs with a typed result | ✅ | both galleries | [Dialogs](messaging-dialogs-windows.md) |
| Windows through `IWindowService` | ✅ | gallery `OpenWindowCommand` | [Windows](messaging-dialogs-windows.md) |
| View model ↔ view binding by `[View]` and convention | ✅ | all screens | [Platforms](platforms.md) |
| Assembly scanning | ✅ | `AddKeelWpf`/`AddKeelAvalonia` | [Getting started](getting-started.md) |
| Trimming/AOT annotations | ✅ | core build | [Platforms](platforms.md) |

## Platform layer (`Keel.Wpf`, `Keel.Avalonia`)

| Feature | WPF | Avalonia | Where it is demonstrated | Docs |
|---|---|---|---|---|
| `ConfigurableApplication` | ✅ | ✅ | both apps | [Getting started](getting-started.md) |
| `AddKeelWpf()` / `AddKeelAvalonia()` | ✅ | ✅ | both apps | [Getting started](getting-started.md) |
| `UseKeelDataTemplates()` | ✅ | ✅ | both apps | [Getting started](getting-started.md) |
| `TypeContent`, `KeyContent` | ✅ | ✅ | both galleries | [Fragments](navigation-fragments.md) |
| `FallbackView`, `WindowView`, `ViewModelTemplateSelector` | ✅ | ✅ | view factory | [Platforms](platforms.md) |
| `InverseBool`, `NullToBool`, `StringEmptyToBool`, `EnumToBool`, `Compare`, `ByteSize` | ✅ | ✅ | both galleries | [Converters](behaviors-triggers-converters.md) |
| `BoolToVisibility`, `NullToVisibility` | ✅ (`Visibility`) | ✅ (`bool`) | both galleries | [Converters](behaviors-triggers-converters.md) |
| `EventToCommand` | ✅ | ✅ | both galleries | [Behaviors](behaviors-triggers-converters.md) |
| `KeyBinding` | ✅ | ✅ | both galleries (`Ctrl+S`) | [Behaviors](behaviors-triggers-converters.md) |
| `Focus`, `SelectAllOnFocus` | ✅ | ✅ | both galleries | [Behaviors](behaviors-triggers-converters.md) |
| `ScrollToEnd` | ✅ | ✅ | both galleries (`ListBox`) | [Behaviors](behaviors-triggers-converters.md) |
| `EnterKeyCommand`, `DoubleClickCommand`, `LongPressCommand` | ✅ | ✅ | both galleries | [Behaviors](behaviors-triggers-converters.md) |
| `DropFilesCommand` | ✅ | ✅ | both galleries | [Behaviors](behaviors-triggers-converters.md) |
| `PasswordBoxBinding` | ✅ | ➖ | WPF gallery | [Platforms](platforms.md) |
| `When`, `DataTrigger`, `MultiDataTrigger`, `PropertyTrigger`, `EventTrigger` | ✅ | ✅ | both galleries | [Triggers](behaviors-triggers-converters.md) |
| `ConditionalStyle` | ✅ | ✅ | documented; triggers use plain styles in the gallery | [Triggers](behaviors-triggers-converters.md) |
| `[DependencyProperty]`, `[AttachedProperty]` | ✅ | ➖ | `ScoreBadge` | [Platforms](platforms.md) |
| `[StyledProperty]`, `[DirectProperty]`, `[AttachedProperty]` | ➖ | ✅ | `ScoreControl` | [Platforms](platforms.md) |

## Test and packaging

| Feature | Status | Docs |
|---|---|---|
| `Keel.Testing` recording dispatcher, dialog host, navigation recorder (repository project, not a package) | ✅ | [Testing](testing-packaging.md) |
| Core, Avalonia, WPF, parity and generator tests | ✅ | [Testing](testing-packaging.md) |
| `--smoke` startup for both samples | ✅ | [Testing](testing-packaging.md) |
| `scripts/pack.sh` and `build/pack.ps1` | ✅ | [Packaging](testing-packaging.md) |
| NuGet package verification (generators, README, icon, XML docs) | ✅ | [Packaging](testing-packaging.md) |
| Publishing both packages to the Forgejo NuGet registry on a `v*` tag | ✅ | [Publishing](testing-packaging.md) |
| Linux and Windows CI workflows | ✅ | [Packaging](testing-packaging.md) |
