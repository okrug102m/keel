# Migrating from CommunityToolkit.Mvvm

Keel covers the parts of CommunityToolkit.Mvvm an application actually uses, with the same names where
they carry meaning. There is no second base class, no separate command namespace to learn and no
`ObservableRecipient` — the global event channel in Keel plays that role.

## Packages

| CommunityToolkit.Mvvm | Keel |
|---|---|
| `CommunityToolkit.Mvvm` | `Keel.Wpf` or `Keel.Avalonia` — one package, the core is inside |
| `ObservableObject` | `Keel.Models.BindableBase` (adds `INotifyPropertyChanging`) |
| `ObservableValidator` | `Keel.Models.ValidatableBase` |

Both generators ship inside the platform package, so there is no separate package to add.

## Observable members

```csharp
// CommunityToolkit.Mvvm
[ObservableProperty]
private int count = 5;

// Keel — field form, the initializer is kept
[Observable]
private int _count = 5;
```

```csharp
// Keel — property form, no backing field in the source
[Observable]
public partial int Count { get; set; }
```

| CommunityToolkit | Keel |
|---|---|
| `[ObservableProperty]` on a field | `[Observable]` on a field or on a partial property |
| `[NotifyPropertyChangedFor(nameof(X))]` | same |
| `[NotifyCanExecuteChangedFor(nameof(CmdCommand))]` | same |
| `partial void OnCountChanging(int value)` | same |
| `partial void OnCountChanged(int value)` | same |
| `partial void OnCountChanging(int oldValue, int newValue)` | not generated; use the single-value hook |
| `[NotifyDataErrorInfo]` | not needed: the generated setter always calls `ValidateProperty`, so the same annotations work on `[Observable]` |

Every `[Observable]` member also raises `PropertyChanging`, so `INotifyPropertyChanging` consumers work.

## Commands

```csharp
// CommunityToolkit.Mvvm
[RelayCommand(CanExecute = nameof(CanSave))]
private void Save() { }

// Keel — identical
[RelayCommand(CanExecute = nameof(CanSave))]
public void Save() { }
```

| CommunityToolkit | Keel |
|---|---|
| `[RelayCommand] void M()` | `RelayCommand` property `MCommand` |
| `[RelayCommand] void M(T value)` | `RelayCommand<T>` property `MCommand` |
| `[RelayCommand] Task M()` | `AsyncRelayCommand` |
| `[RelayCommand] Task<T> M()` | `AsyncRelayCommand`; the result is dropped, as in CommunityToolkit |
| `[RelayCommand] ValueTask M()` | `AsyncRelayCommand` |
| `[RelayCommand] Task M(CancellationToken token)` | `AsyncRelayCommand`, cancellation through the token |
| `AllowConcurrentExecutions`, `FlowExceptionsToTaskScheduler`, `IncludeCancelCommand` | same properties on the attribute |
| `IRelayCommand`, `IRelayCommand<T>`, `IAsyncRelayCommand<T>` | same names in `Keel.Commands` |
| `NotifyCanExecuteChanged()` | same |
| `IsRunning`, `ExecutionTask`, `CanBeCanceled`, `Cancel()` | same |
| `MCommand.CanExecute(x)`, `MCommand.Execute(x)` | typed overloads, no cast needed |

Keel adds two things on top: `ExecuteAsync(parameter)` returns the running task, and failures that are not
cancellation are reported through `ExecutionFailed` instead of being swallowed by `async void`.

Differences to know about:

* `ExecutionTask` keeps the last execution after it completes; `IsRunning` is the flag to check.
* A command that is disabled while running raises `CanExecuteChanged` twice per run: once on start, once on
  completion. The framework never polls `CanExecute`.

## Validation

```csharp
// CommunityToolkit.Mvvm
public partial class OrderViewModel : ObservableValidator
{
    [ObservableProperty]
    [Required]
    private string? number;
}

// Keel — the same attributes, no [NotifyDataErrorInfo] needed
public partial class OrderViewModel : ValidatableBase
{
    [Observable]
    [Required]
    public partial string? Number { get; set; }
}
```

`HasErrors`, `GetErrors`, `ErrorsChanged`, `ValidateProperty`, `ValidateAllProperties` and `ClearErrors` behave
as in CommunityToolkit.Mvvm. The difference: the generated setter validates only the property it writes, so a
cross-property rule still needs an explicit `ValidateAllProperties()` call.

## Messenger

`CommunityToolkit.Mvvm.Messaging.WeakReferenceMessenger` and `StrongReferenceMessenger` are replaced by
`Keel.Abstractions.IMessengerService`, one channel per screen, so subscribers die with the screen and the
message types are the only contract.

## What Keel deliberately does not have

A container, logging, localisation, themes, HTTP or gRPC clients, regions, URL navigation, reactive
streams. Those belong to the application or to a library that owns that concern; Keel stays the MVVM layer.
