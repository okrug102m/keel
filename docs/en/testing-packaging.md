# Testing and packaging

[English](testing-packaging.md) · [Русский](../ru/testing-packaging.md)

## Testing

`Keel.Testing` gives a view model test three seams without a window system:

| Type | Use |
|---|---|
| `RecordingUiDispatcher` | queues work so a test decides when the UI thread runs; `RunPending()` drains the queue |
| `DelegateDialogHost` | answers a dialog through a delegate or with a prepared dialog |
| `NavigationRecorder` | records `NavigateTo`/`Back` calls and raises `Navigated` on demand |

```csharp
var navigation = new NavigationRecorder();
var viewModel = new DetailsViewModel(navigation);

viewModel.OpenCommand.Execute(null);

Assert.Equal([typeof(OrderViewModel)], navigation.Navigations);
```

The repository has six test projects:

```bash
dotnet test tests/Keel.Tests/Keel.Tests.csproj                              # core, any OS
dotnet test tests/Keel.Avalonia.Tests/Keel.Avalonia.Tests.csproj            # headless Avalonia, any OS
dotnet test tests/Keel.Wpf.Tests/Keel.Wpf.Tests.csproj                      # WPF layer, Windows only
dotnet test tests/Keel.Parity.Tests/Keel.Parity.Tests.csproj                # WPF/Avalonia source parity
dotnet test tests/Keel.Wpf.Generators.Tests/Keel.Wpf.Generators.Tests.csproj
dotnet test tests/Keel.Avalonia.Generators.Tests/Keel.Avalonia.Generators.Tests.csproj
```

The examples have a deterministic smoke switch that opens the feature gallery:

```bash
dotnet src/Example/WpfApp/bin/Release/net10.0-windows/WpfApp.dll --smoke
dotnet src/Example/AvaloniaApp/bin/Release/net10.0/AvaloniaApp.dll --smoke
```

## Packaging

All packages share one version in `build/Version.props`. Build the packages with one command:

```bash
./scripts/pack.sh          # Linux, macOS, Git Bash
pwsh ./build/pack.ps1      # Windows PowerShell 7; on 5.1 use: powershell -NoProfile -File ./build/pack.ps1
```

Both scripts run `dotnet pack -c Release -o artifacts` for `Keel`, `Keel.Wpf`, `Keel.Avalonia`,
`Keel.Testing` and `Keel.Analyzers`, then verify the package contents.

Each package contains:

* `lib/<tfm>/<assembly>.dll` and the XML documentation;
* `README.md` and `icon.png`;
* `analyzers/dotnet/cs` with the source generator or analyzer that belongs to the package:
  `Keel.Generators.dll` in `Keel`, `Keel.Wpf.Generators.dll` in `Keel.Wpf`,
  `Keel.Avalonia.Generators.dll` in `Keel.Avalonia`, the analyzer and code fix in `Keel.Analyzers`.

`Keel.Generators`, `Keel.Wpf.Generators` and `Keel.Avalonia.Generators` are not published separately: they
are implementation details of the package that consumes them.

## CI

* `.forgejo/workflows/build.yml` and `.github/workflows/build.yml` — restore, `dotnet format
  --verify-no-changes`, build, core and headless Avalonia tests, pack and upload the artifacts.
* `.forgejo/workflows/windows.yml` and `.github/workflows/windows.yml` — build and the WPF test project on
  `windows-latest`.

The repository is mirrored between Forgejo and GitHub, so both copies of each workflow must stay identical.
