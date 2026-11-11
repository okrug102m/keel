# Ядро

[English](../en/core.md) · **Русский**

## Модели и уведомления

`ViewModel` и `Fragment` наследуются от `BindableBase`: `INotifyPropertyChanged` и
`INotifyPropertyChanging` без опроса и рефлексии.

```csharp
public partial class CounterViewModel : ViewModel
{
    [Observable]
    [NotifyPropertyChangedFor(nameof(IsPositive))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial int Count { get; set; }

    public bool IsPositive => Count > 0;

    partial void OnCountChanged(int value) { /* после записи значения */ }

    [RelayCommand(CanExecute = nameof(IsPositive))]
    private void Save() { }
}
```

Поддерживаются обе формы: partial-свойство и приватное поле (`[Observable] private int count;`
генерирует `Count`).

## Команды

```csharp
[RelayCommand] private void Start() { }                        // RelayCommand
[RelayCommand] private void Select(string item) { }            // RelayCommand<string>
[RelayCommand] private Task LoadAsync(CancellationToken ct) { } // AsyncRelayCommand
[RelayCommand(IncludeCancelCommand = true)] private Task SaveAsync(CancellationToken ct) { }
```

`AsyncRelayCommand` выключается на время выполнения, если не включён `AllowConcurrentExecutions`,
отдаёт `ExecutionTask`, `IsRunning`, `Cancel()` и сообщает об ошибках через `ExecutionFailed`.
`IncludeCancelCommand` добавляет `SaveCancelCommand`.

## Валидация

```csharp
public partial class OrderViewModel : ValidatableBase
{
    [Observable]
    [Required]
    [StringLength(20, MinimumLength = 3)]
    public partial string? Number { get; set; }
}
```

Сгенерированный сеттер вызывает `ValidateProperty`; `HasErrors`, `GetErrors` и `ErrorsChanged` приходят
из `INotifyDataErrorInfo`. `ValidateAllProperties()` проверяет все размеченные свойства.

## Коллекции

`ObservableRangeCollection<T>` даёт `AddRange`, `ReplaceAll`, `ApplySort` и `RemoveAll` — одно событие
`Reset` на вызов вместо события на каждый элемент. `ObservableDictionary<TKey, TValue>` поднимает
`INotifyCollectionChanged` и сохраняет свой comparer.

## Busy и инфраструктура

```csharp
public BusyState Busy { get; } = new();

[RelayCommand]
private Task RefreshAsync(CancellationToken ct) =>
    Busy.RunAsync(async token =>
    {
        await Task.Delay(300, token);
    }, ct);
```

| Тип | Назначение |
|---|---|
| `BusyState` | `IsBusy`, `Error`, `Exception`, `RunAsync`; вложенные вызовы считаются |
| `Debouncer` | один запуск после остановки вызовов (поиск) |
| `Throttler` | не больше одного запуска за интервал (кнопка обновления) |
| `DisposableBag` | освобождает все подписки экрана в `OnDestroy` |
| `IUiDispatcher` | единый шов UI-потока; платформенные пакеты регистрируют свой |

## Потоки

`SetProperty` поднимает событие в вызывающем потоке. WPF маршалит скалярные обновления привязок на
UI-поток, Avalonia этого не гарантирует, а коллекции нужно менять на UI-потоке. В циклах, запущенных из
lifecycle-хука, сохраняйте контекст или маршальте явно через `IUiDispatcher`:

```csharp
await Task.Delay(100, token).ConfigureAwait(true);   // возврат на UI-поток
```

Не блокируйте UI-поток через `.Wait()` или `.Result`; используйте `AsyncRelayCommand` или `async`-методы.
