# Quality baseline — Keel 5.4.0

- Commit: `fe4d5c7` (`v5.4.0`)
- Date: 2026-12-04
- Runtime: .NET 10.0.15, X64 RyuJIT AVX2, Debian GNU/Linux 13, Intel Core i5-8500.
- Benchmark job: BenchmarkDotNet ShortRun (3 warmup, 3 iterations), `MemoryDiagnoser`; 1,000,000
  operations per invoke.

## Benchmark baseline

| Workload | Mean | Allocated | Notes |
| --- | ---: | ---: | --- |
| `BindableBase` set, no `[DependsOn]` | 2.6 ns | 0 B | generated `[Observable]` setter; static event arguments |
| `BindableBase` set, `[DependsOn]` notification | 44.7 ns | 24 B | one real dependent notification; the dependent `PropertyChangedEventArgs` is allocated |

The hot-path benchmark uses the real generators. A set without a dependent member allocates nothing; a set that
raises a dependent notification pays for that notification only.

## Leak baseline

The leak tests create and drop 1000 instances, keep `WeakReference`s to the view model and its task, run
`GC.Collect` + `WaitForPendingFinalizers` three times and assert that every reference is dead:

```text
Keel.Tests.Quality.LeakTests
  Navigation_ReleasesAThousandScreensAndTheirTasks
  Dialogs_ReleaseAThousandScreensAndTheirTasks
  Destroy_UnsubscribesFromPropertyChanged

Keel.Avalonia.Tests.Quality.LeakTests
  Overlays_ReleaseAThousandScreensAndTheirTasks
  Windows_ReleaseAThousandScreensAndTheirTasks
```

The Avalonia window test needs one final dispatcher `Relay()` before collecting: the last window close is
processed as a queued UI operation. Without that relay the just-closed window is still alive; it is a test-timing
artifact, not a retained window after the queue is drained.

## Verification

- `dotnet build Keel.sln -c Release`: succeeded, 0 errors. One warning comes from `samples/AvaloniaWeb` about
  WebAssembly native references not being linked because `WasmBuildNative` is off.
- `dotnet test`: 1186 tests (`Keel.Tests` 817, `Keel.Avalonia.Tests` 231, `Keel.Generators.Tests` 119,
  `Keel.Avalonia.Generators.Tests` 19), including the 50 mutation-regression tests added for issue #8. The
  full parallel run passed 1185/1186; the only failure is the timing guard below, and CI passed 1186/1186.
- `NavigationPerformanceTests` passes in isolation (2/2). A full parallel solution run on a busy host can exceed
  its 500 ms budget; the same guard is unaffected by the code under test.
- `dotnet format Keel.sln --verify-no-changes --no-restore`: exit 0.
- `bash .agents/skills/keel/scripts/check-version.sh`: skill and package version agree.
- `bash .agents/skills/keel/scripts/check-coverage.sh .`: all README sections are mapped.
- GitHub Actions run [`47246499318`](https://github.com/okrug102m/keel/actions/runs/47246499318):
  build, desktop/Android/iOS packs and NuGet.org publish succeeded; all five 5.4.0 packages are indexed on
  nuget.org.
