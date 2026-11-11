# Messaging, dialogs, windows

[English](messaging-dialogs-windows.md) · [Русский](../ru/messaging-dialogs-windows.md)

## Global event channel

`IMessengerService` is one channel per screen scope. A message type is the only contract between publisher
and subscriber.

```csharp
_messenger.Subscribe<Saved>(OnSaved);                          // weak, method group
_subscriptions.Add(_messenger.Subscribe<Saved>(OnSavedStrong,
    new MessageSubscription { Weak = false, DispatchToUi = true }));
_subscriptions.Add(_messenger.Subscribe<Saved>(
    async (message, token) => await ReloadAsync(message, token)));
```

| Option | Meaning |
|---|---|
| `Weak` | the target is held weakly (default for `Action<T>`); dead subscriptions are pruned on publish |
| `Filter` | receives only messages the predicate accepts |
| `DispatchToUi` | the handler runs on the UI thread through `IUiDispatcher` |
| `Errors` | `Throw` aggregates failures; `Ignore` lets one broken subscriber stay silent |

Weak subscriptions reject closures: use a method group, otherwise the state would be collected. Async
handlers are strong by default and must be disposed.

Request/response:

```csharp
_subscriptions.Add(_messenger.Respond<LoadRequest, Order>(request => _repository.Get(request.Id)));
var order = await _messenger.RequestAsync<LoadRequest, Order>(new LoadRequest(42));
```

A missing responder throws `InvalidOperationException`; a throwing responder surfaces as a faulted task.

## Dialogs

```csharp
public partial class NameDialogViewModel : DialogViewModel<string>
{
    [Observable] public partial string? Name { get; set; }

    [RelayCommand] private void Accept() => Close(Name ?? string.Empty);
    [RelayCommand] private void Decline() => Cancel();
}

var result = await _dialogs.ShowAsync<NameDialogViewModel, string>();
```

`DialogViewModel<TResult>` exposes `Result`; the first `Close`/`Cancel` wins. `DialogService` creates the
dialog in its own scope, runs `OnCreated`/`OnDestroy`, shows it through the platform `IDialogHost`, and
returns `null` when the dialog is cancelled or the wait is cancelled. Cancellation before the window is
shown closes it as soon as it opens instead of leaving it hanging.

## Windows

```csharp
await _windows.ShowAsync<AboutViewModel>(modal: true, cancellationToken);
```

`IWindowService` resolves the view model from its own scope, shows `WindowView` around its view, and
completes when the window closes. A managed view model (anything except `IWindowViewModel`, which is owned
by the container) gets `OnCreated`/`OnDestroy` and the scope services. The scope is disposed with the
window.
