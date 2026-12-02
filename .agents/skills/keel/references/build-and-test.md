# Build, test, package

## Packages

One version across the family (`build/Version.props` in the Keel repository). A project references the package of its
head only; `Keel.Avalonia` carries the core, both generators and the Avalonia layer.

| Package | Target |
|---|---|
| `Keel.Avalonia` | `net10.0` |
| `Keel.Avalonia.Android` | `net10.0-android` |
| `Keel.Notifications.Android` | `net10.0-android` |
| `Keel.Avalonia.iOS` | `net10.0-ios` |
| `Keel.Avalonia.Web` | `net10.0-browser` |

`Keel`, `Keel.Testing` and the generator projects are not packable.

## Tests

```bash
dotnet test tests/Keel.Tests/Keel.Tests.csproj
dotnet test tests/Keel.Avalonia.Tests/Keel.Avalonia.Tests.csproj
dotnet test tests/Keel.Generators.Tests/Keel.Generators.Tests.csproj
dotnet test tests/Keel.Avalonia.Generators.Tests/Keel.Avalonia.Generators.Tests.csproj
```

All four run on any OS without Android or iOS workloads.

## Samples

```bash
dotnet build samples/AvaloniaApp/AvaloniaApp.csproj
dotnet samples/AvaloniaApp/bin/Release/net10.0/AvaloniaApp.dll --smoke
dotnet samples/AvaloniaApp/bin/Release/net10.0/AvaloniaApp.dll --smoke=feed

dotnet run --project samples/AvaloniaWeb/AvaloniaWeb.csproj
dotnet publish samples/AvaloniaWeb/AvaloniaWeb.csproj -c Release
# bin/Release/net10.0-browser/publish/wwwroot

dotnet workload install android
dotnet build samples/AvaloniaMobile/AvaloniaMobile.csproj -c Release
# bin/Release/net10.0-android/com.example.keelmobile-Signed.apk
```

Demo routes for `--smoke=<route>`: `home`, `forms`, `feed`, `commands`, `messaging`, `navigation`, `misc`,
`detail`, `overlays`, `dialogs`, `behaviors`, `notifications`, `layout`.

`AvaloniaMobile` is deliberately outside `Keel.sln`; `AvaloniaWeb` is inside it, so the repository-level build needs
`wasm-tools`.

## Pack

```bash
./scripts/pack.sh                 # desktop, web, Android, iOS (needs the workloads)
./scripts/pack.sh --no-mobile     # desktop and web
./scripts/pack.sh --desktop-only  # Keel.Avalonia
```

Each package contains its assembly, XML docs, `README.md` and `icon.png`; `Keel.Avalonia` also carries `Keel.dll`,
its XML docs and `analyzers/dotnet/cs` with both generators.

## CI (`.github/workflows/build.yml`)

| Job | Runner | What |
|---|---|---|
| build | ubuntu | restore, `dotnet format --verify-no-changes`, build, four test projects |
| pack-desktop | ubuntu | `wasm-tools`, packs desktop + web |
| pack-android | ubuntu | `android`, packs Android packages |
| pack-ios | macos | `ios`, packs the iOS package |
| publish | ubuntu | manual `publish` input only; a `v*` tag alone publishes nothing |

## Publish

```bash
NUGET_SOURCE=<feed index.json> NUGET_TOKEN=<write:package> ./scripts/publish.sh
```

`--skip-duplicate` makes a repeated run harmless. GitHub Packages is used by the manual `publish` job.

## Working on a consumer project

1. `dotnet --version` → 10.x.
2. `dotnet list package` → `Keel.Avalonia` 5.3.0.
3. `dotnet build <project>` — one project, one head.
4. `dotnet test <test-project>` when the project has one.
5. Smoke: run the app and open the screens that the change touches.
