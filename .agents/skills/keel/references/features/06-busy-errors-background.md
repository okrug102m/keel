# Busy state, errors and background work

**Use when** replacing `IsBusy`/`Error` flags, catching every failure by hand, debouncing a search box, throttling
a refresh button, or running "latest wins" work.

**README:** `#busy-state-errors-and-background-work`.

## Replace

```csharp
public BusyState Busy { get; } = new(
    exception => $"Operation failed: {exception.Message}",   // Error text
    exception => logger.LogWarning(exception, "request failed")); // logging hook

[Command]
private Task RefreshAsync(CancellationToken token) =>
    Busy.RunAsync(async t => { await api.RefreshAsync(t); }, token);

[Command] private void Run() => FailAsync().FireAndForget(ex => Status = ex.Message);

private readonly Debouncer _search = new();
partial void OnQueryChanged(string? value) => _search.Debounce(TimeSpan.FromMilliseconds(300), () => Load(value));

private readonly Throttler _refresh = new();
[Command] private void Refresh() => _refresh.Throttle(TimeSpan.FromSeconds(1), () => Status = "refreshed");

private readonly LatestOperation _latest = new();
partial void OnFilterChanged(string value) => _latest.Run(token => LoadAsync(value, token));
```

| Type | Role |
|---|---|
| `BusyState` | `IsBusy`, `Error`, `Exception`, `RunAsync`, `onError`; nested calls counted |
| `AsyncState<T>` | `BusyState` + `Value`, `HasValue`, `UpdatedAt`; a failure keeps the last value; overlapping runs publish only the latest started |
| `LatestOperation` | cancels the previous run and ignores a stale completion |
| `KeelRuntime` | `ErrorText`, `UnhandledError` — one receiver for background failures |
| `FireAndForget` | observes the exception; cancellation is silent |
| `Debouncer` / `Throttler` | one run after the calls stop / at most one per interval |
| `DisposableBag` | every subscription released in `OnDestroy` |
| `UiThreadGuard` | reports `SetProperty` off the UI thread in tests |

**Platforms:** everywhere. `BusyHost` draws `BusyState` and marshals to the UI thread itself; `AsyncContent`
adds the empty layer: `State`, `IsEmpty`, `EmptyContent`, `RetryCommand`, `BusyContent`, `ErrorTemplate`.

**Sample:** `samples/AvaloniaApp/ViewModels/FeedViewModel.cs` (`BusyState`, `Debouncer`), `MiscViewModel.cs`.

**Traps:** `async void` instead of `FireAndForget`; catching an exception only to log it when the `BusyState`
constructor hook already does; using `PagedSource` and `LatestOperation` for the same request; a `BusyState` shared
between two independent operations (nested counter hides one finishing early).

**Verify:** a test with `RecordingUiDispatcher` asserting `IsBusy` transitions, `Error` text, and that a
cancelled run does not set `Error`.
