# Core

[English](core.md) · [Русский](../ru/core.md)

## View models and change notification

`ViewModel` and `Fragment` derive from `BindableBase`: `INotifyPropertyChanged` and
`INotifyPropertyChanging` with no polling and no reflection.

```csharp
public partial class CounterViewModel : ViewModel
{
    [Observable]
    [NotifyPropertyChangedFor(nameof(IsPositive))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial int Count { get; set; }

    public bool IsPositive => Count > 0;

    partial void OnCountChanged(int value) { /* after the value is written */ }

    [RelayCommand(CanExecute = nameof(IsPositive))]
    private void Save() { }
}
```

Both forms are supported: a partial property and a private field
(`[Observable] private int count;` generates `Count`).

## Commands

```csharp
[RelayCommand] private void Start() { }                       // RelayCommand
[RelayCommand] private void Select(string item) { }           // RelayCommand<string>
[RelayCommand] private Task LoadAsync(CancellationToken ct) { } // AsyncRelayCommand
[RelayCommand(IncludeCancelCommand = true)] private Task SaveAsync(CancellationToken ct) { }
```

`AsyncRelayCommand` disables itself while running unless `AllowConcurrentExecutions` is set, exposes
`ExecutionTask`, `IsRunning`, `Cancel()`, and reports failures through `ExecutionFailed`. A generated
`IncludeCancelCommand` adds `SaveCancelCommand`.

## Validation

```csharp
public partial class OrderViewModel : ValidatableBase
{
    [Observable]
    [Required]
    [StringLength(20, MinimumLength = 3)]
    public partial string? Number { get; set; }
}
```

The generated setter calls `ValidateProperty`; `HasErrors`, `GetErrors` and `ErrorsChanged` come from
`INotifyDataErrorInfo`. `ValidateAllProperties()` validates every annotated property.

## Collections

`ObservableRangeCollection<T>` adds `AddRange`, `ReplaceAll`, `ApplySort` and `RemoveAll`, each raising one
`Reset` instead of one event per item. `ObservableDictionary<TKey, TValue>` raises
`INotifyCollectionChanged` and keeps its comparer.

## Busy state and infrastructure

```csharp
public BusyState Busy { get; } = new();

[RelayCommand]
private Task RefreshAsync(CancellationToken ct) =>
    Busy.RunAsync(async token =>
    {
        await Task.Delay(300, token);
    }, ct);
```

| Type | Purpose |
|---|---|
| `BusyState` | `IsBusy`, `Error`, `Exception`, `RunAsync`; nested calls are counted |
| `Debouncer` | one run after the calls stop (search box) |
| `Throttler` | at most one run per interval (refresh button) |
| `DisposableBag` | releases every subscription of a screen in `OnDestroy` |
| `IUiDispatcher` | one UI-thread seam; platform packages register their own |

## Threading

`SetProperty` raises on the calling thread. WPF marshals scalar binding updates to the UI thread, Avalonia
does not guarantee it, and collections must be changed on the UI thread. Keep the UI context in loops
started from a lifecycle hook, or marshal explicitly through `IUiDispatcher`:

```csharp
await Task.Delay(100, token).ConfigureAwait(true);   // back to the UI thread
```

Do not block the UI thread with `.Wait()` or `.Result`; use `AsyncRelayCommand` or `async` methods.
