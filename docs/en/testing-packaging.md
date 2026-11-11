# Testing and packaging

**English** · [Русский](../ru/testing-packaging.md)

## Testing

`Keel.Testing` — the test project in this repository, not a package — gives a view model test three seams
without a window system:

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

Both packages share one version in `build/Version.props`. Build the packages with one command:

```bash
./scripts/pack.sh          # Linux, macOS, Git Bash
pwsh ./build/pack.ps1      # Windows PowerShell 7; on 5.1 use: powershell -NoProfile -File ./build/pack.ps1
```

Both scripts run `dotnet pack -c Release -o artifacts` for `Keel.Wpf` and `Keel.Avalonia`, then verify the
package contents. `Keel`, `Keel.Testing` and the generator projects are not packable.

Each package contains:

* `lib/<tfm>/Keel.dll` and its XML documentation — the core; no separate core package exists;
* `lib/<tfm>/Keel.Wpf.dll` or `Keel.Avalonia.dll` and the XML documentation;
* `README.md` and `icon.png`;
* `analyzers/dotnet/cs` with both generators: `Keel.Generators.dll` (`[Observable]`, `[RelayCommand]`) and
  `Keel.Wpf.Generators.dll` or `Keel.Avalonia.Generators.dll`.

The package dependencies are `Microsoft.Extensions.DependencyInjection` (plus `Avalonia` for
`Keel.Avalonia`); a consumer needs nothing else.

## Publishing

`scripts/publish.sh` pushes `artifacts/*.nupkg` to the Forgejo NuGet registry of the repository owner:

```bash
FORGEJO_URL=http://host:3000 NUGET_TOKEN=<token with write:package> ./scripts/publish.sh
```

`--skip-duplicate` makes a repeated run harmless, and each package is linked to the repository, so it shows
up on the repository's Packages page. The `build` workflow does the same on a `v*` tag, using the
`NUGET_TOKEN` repository secret.

## CI

* `.forgejo/workflows/build.yml` and `.github/workflows/build.yml` — restore, `dotnet format
  --verify-no-changes`, build, core and headless Avalonia tests, pack, upload the artifacts and, on a `v*` tag,
  publish the packages to the Forgejo NuGet registry.
* `.forgejo/workflows/windows.yml` and `.github/workflows/windows.yml` — build and the WPF test project on
  `windows-latest`.

The repository is mirrored between Forgejo and GitHub, so both copies of each workflow must stay identical.
