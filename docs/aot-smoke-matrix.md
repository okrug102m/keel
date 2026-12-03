# AOT and trimming smoke matrix

The core and the Avalonia layer are built with `IsAotCompatible=true`, so the trimming and AOT analyzers run on
every build. This matrix is the manual smoke check around that build-time proof.

| Target | Command | What it proves |
| --- | --- | --- |
| Core library | `dotnet build src/Keel/Keel.csproj -c Release` | No `IL2xxx`/`IL3xxx` warnings from the core and its generator. |
| Avalonia layer | `dotnet build src/Keel.Avalonia/Keel.Avalonia.csproj -c Release` | The view and navigation paths stay trim-safe. |
| Desktop, trimmed | `dotnet publish samples/AvaloniaApp/AvaloniaApp.csproj -c Release -r linux-x64 -p:PublishTrimmed=true` | Generated tables, view pairs and the convention resolver survive trimming. |
| Desktop, NativeAOT | `dotnet publish samples/AvaloniaApp/AvaloniaApp.csproj -c Release -r linux-x64 -p:PublishAot=true` | The application starts with no reflection fallback on the navigation path. |
| Web, AOT | `dotnet publish samples/AvaloniaWeb/AvaloniaWeb.csproj -c Release -p:RunAOTCompilation=true` | The browser head links the native assets and starts. |
| Android, AOT | `dotnet publish samples/AvaloniaApp/AvaloniaApp.csproj -c Release -f net10.0-android -p:AndroidEnableProfiledAot=true` | The mobile head runs with profiled AOT. |

Run the desktop smoke after adding a module, an explicit pair or `BindByName`; those are the paths that use
`Type` values and must remain rooted by `typeof(...)` or `DynamicDependency`.

Benchmarks: `dotnet run -c Release --project tests/Keel.Benchmarks -- --filter *Navigation*` compares the
navigation move with `docs/quality-baseline.md`. A regression is a change outside the baseline noise of the
host; record the new mean and allocation in that file when the change is intentional.
