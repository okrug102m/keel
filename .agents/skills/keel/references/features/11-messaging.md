# Message channel

**Use when** a fragment tells the screen what happened, screens exchange an event, or a request needs a typed
answer.

**README:** `#message-channel`.

## Replace

```csharp
[MessageHandler]
private void OnOrderUpdated(OrderUpdated message) => Status = message.Id;

[MessageHandler(Scope = MessageScope.Application, DispatchToUi = true)]
private Task OnSignedOut(SignedOut message, CancellationToken token) => CloseAllAsync(token);

[Command]
[Publishes(typeof(OrderSaved))]
private Task SaveAsync(CancellationToken token) => repository.SaveAsync(token);

_subscriptions.Add(_messenger.Subscribe<FeatureMessage>(OnMessage));
_subscriptions.Add(_messenger.Subscribe<FeatureMessage>(OnMessage,
    new MessageSubscription<FeatureMessage> { Filter = m => m.Value % 2 == 0 }));
_subscriptions.Add(_messenger.Respond<LoadRequest, Order>(r => _repository.Get(r.Id)));
var order = await _messenger.RequestAsync<LoadRequest, Order>(new LoadRequest(42));
```

- `IMessengerService` is scoped to a screen; `IApplicationMessenger` is the singleton channel for events that
  outlive a screen.
- Options: `Weak` (default for `Action<T>`; closures are collected — use a method group or `Weak = false`),
  `Filter`, `DispatchToUi`, `Errors` (`Throw`/`Ignore`). Async handlers are strong and must be disposed
  (`DisposableBag` in `OnDestroy`).
- `Publish` runs synchronous handlers on the calling thread; on the UI thread it refuses a channel with an async
  handler (`InvalidOperationException`) — use `PublishAsync`.
- `[Publishes]` publishes only after a successful command and uses `PublishAsync`; its failures reach
  `KeelRuntime.UnhandledError`.
- Request/response: one responder per request type on the screen; a missing responder throws; a throwing one
  faults the task.

**Platforms:** everywhere.

**Sample:** `samples/AvaloniaApp/ViewModels/MessagingViewModel.cs`, `Models/MessageModels.cs`,
`Views/MessagingView.axaml`.

**Traps:** a weak subscription over a lambda that captures state; a `[MessageHandler]` on a type that is not a
`ManagedObject` (never subscribed); publishing on a background thread and expecting UI-thread handlers
(`DispatchToUi`); leaving async subscriptions undisposed.

**Verify:** a test asserting one delivery per publish, filter behaviour, and that `OnDestroy` releases the handler.
