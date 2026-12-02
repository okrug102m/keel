# Commands

**Use when** replacing `ICommand` implementations, wiring a button, adding async work, cancellation or a
`CanExecute` predicate.

**README:** `#commands`.

## Replace

```csharp
[Command] private void Increment() => Count++;

[Command] private void AddFiles(string[]? paths) { /* parameter is the command parameter */ }

[Command(CanExecute = nameof(CanSave), WithCancelCommand = true)]
private async Task<bool> SaveAsync(CancellationToken token) => await Busy.RunAsync(..., token);

private bool CanSave() => !Form.HasErrors && !string.IsNullOrWhiteSpace(Form.Name);
```

- Generated names: `IncrementCommand`, `SaveCommand`, `SaveCancelCommand`.
- `AsyncRelayCommand` disables itself while running unless `AllowConcurrent` is set; exposes `ExecutionTask`,
  `IsRunning`, `Cancel()`, `ExecutionFailed`; a failure without a subscriber goes to `KeelRuntime.UnhandledError`.
- `CanExecuteChanged` is raised by `NotifyCanExecuteChanged()` (the generator wires it to `[Notifies]`/`[DependsOn]`
  members). `RaiseCanExecuteChanged()` and `IsExecuting` were removed in 5.3.0.
- `[Command(RequiresValid = true)]` binds `CanExecute` to `!HasErrors`; the type must implement
  `INotifyDataErrorInfo` (`KEEL013`).
- `[Publishes(typeof(Message))]` publishes after success only; a failing command publishes nothing.
- A command property is lazy and is created on first read; binding only the command is enough for its
  `[DependsOn]` subscriptions to start.

**Platforms:** everywhere. Do not use `.Wait()`/`.Result` on the UI thread; use the async command.

**Sample:** `samples/AvaloniaApp/ViewModels/CommandsViewModel.cs`, `Views/CommandsView.axaml`.

**Traps:** writing `new RelayCommand(...)` next to `[Command]` duplicates the surface; raising
`CanExecuteChanged` by hand where `[DependsOn]` already covers the source; forgetting `WithCancelCommand = true`
and then looking for a cancel command.

**Verify:** build; a test that asserts `CanExecute` before/after the source changes and that a failure reaches
`ExecutionFailed` or `KeelRuntime.UnhandledError`.
