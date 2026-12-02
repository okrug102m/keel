# Testing

**Use when** adding view model tests, replacing a hand-rolled fake of navigation/dialogs/overlays, or running the
Keel test suites.

**README:** `#testing`.

## `Keel.Testing`

It is a project in the Keel repository (`src/Keel.Testing`), not a package. A consumer either copies the patterns or
references the project.

| Type | Use |
|---|---|
| `TestServices` | `Build(services => …)` / `Create`: framework services + `RecordingUiDispatcher`, `ValidateOnBuild` on; no scanning |
| `RecordingUiDispatcher` | queues UI work; `RunPending()` drains it; `Posted` counts |
| `DelegateDialogHost` | answers a dialog through a delegate or a prepared dialog |
| `NavigationRecorder` | records `NavigateTo`/`Back`, raises `Navigated` on demand |
| `TestOverlayService` | shows/closes/updates overlays without a host; keeps the last options |

```csharp
using var provider = TestServices.Build(services => services.AddScoped<OrderViewModel>());
var dispatcher = provider.GetRequiredService<RecordingUiDispatcher>();
var screen = provider.CreateScope().ServiceProvider.GetRequiredService<OrderViewModel>();

await screen.LoadAsync(CancellationToken.None);
dispatcher.RunPending();
Assert.Empty(screen.Error);
```

```csharp
var recorder = new NavigationRecorder();
recorder.NavigateTo<AnswerDialog>();
Assert.Equal([typeof(AnswerDialog)], recorder.Navigations);
```

- Headless Avalonia tests use `AvaloniaTestHost`; a window needs a final `Relay()` before GC, otherwise the last
  close is still queued (see `tests/Keel.Avalonia.Tests/Quality/LeakTests.cs`).
- Asynchronous failure tests need a `TaskCompletionSource` gate — `Task.Yield()` is a flake, because the
  continuation can run before the synchronous call returns.

## Suites

```bash
dotnet test tests/Keel.Tests/Keel.Tests.csproj
dotnet test tests/Keel.Avalonia.Tests/Keel.Avalonia.Tests.csproj
dotnet test tests/Keel.Generators.Tests/Keel.Generators.Tests.csproj
dotnet test tests/Keel.Avalonia.Generators.Tests/Keel.Avalonia.Generators.Tests.csproj
```

**Platforms:** any OS; no Android SDK or workload needed for these four.

**Traps:** scanning the test assembly through `TestServices` (it deliberately does not); asserting `IsBusy`
before `RunPending()`; using a real dispatcher in a unit test; forgetting to dispose the provider.

**Verify:** the test command output, not the exit code alone.
