# Threading

**Use when** a background loop updates bound state, a collection is changed from a worker, or tests must control
when UI work runs.

**README:** `#threading`.

## Rules

- `SetProperty` raises on the calling thread. Avalonia does not guarantee a scalar binding update arrives on the UI
  thread, and collections must change there.
- Stay on the UI context in loops started from a lifecycle hook:
  `await Task.Delay(100, token).ConfigureAwait(true);`
- Or marshal explicitly through `IUiDispatcher` (`Post`/`InvokeAsync`).
- Never block the UI thread with `.Wait()`/`.Result`; use `AsyncRelayCommand` or async methods.
- `IUiDispatcher` is the single seam: the head registers the platform implementation (the core registers an
  immediate one), and `Keel.Testing` provides `RecordingUiDispatcher` with `RunPending()`.
- `UiThreadGuard` (`Keel.Diagnostics`) reports a `SetProperty` off the UI thread; tests use it to catch accidental
  cross-thread writes. Port events (connectivity, background session) are raised on the UI thread unless
  `KeelOptions.RaisePortEventsOnUiThread = false`.
- `BusyHost` marshals `BusyState` changes to the UI thread itself.

**Platforms:** everywhere.

**Sample:** no gallery screen; the README and `tests/Keel.Tests/Runtime/UiThreadGuardTests.cs` are the reference.

**Traps:** `ConfigureAwait(false)` in a loop that updates the view model; a timer callback touching
`ObservableRangeCollection`; `Dispatcher.UIThread.InvokeAsync` where `IUiDispatcher` is the injected seam; assuming
`Publish` marshals to the UI thread (use `MessageSubscription.DispatchToUi`).

**Verify:** a test with `RecordingUiDispatcher` asserting the order; a `UiThreadGuard` test for a cross-thread
write.
