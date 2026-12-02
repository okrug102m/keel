# Web head (WebAssembly)

**Package:** `Keel.Avalonia.Web` (`net10.0-browser`). **Workload:** `wasm-tools`.
**Sample:** `samples/AvaloniaWeb` — inside `Keel.sln`, so a root build of the repository needs the workload.

## Entry

```csharp
public partial class App : Keel.ConfigurableApplication
{
    protected override IReadOnlyList<Type> RegisterServices(IServiceCollection services) =>
        services.AddKeelWeb(Registration!, PluginAssemblies);

    // Program.cs of a WebAssembly project:
    // public static Task Main(string[] args) => BuildAvaloniaApp().StartBrowserAppAsync("out");
}
```

`AddKeelWeb(...)` = `AddKeelAvalonia(...)` + the ports of a page. Create the root view model before the first
navigation: it subscribes to the stack in its constructor, and a root created later shows an empty screen.
The root is `views:ApplicationRoot Content="{Binding Current}"`, as everywhere else.

## Ports of a page

| Port | Web implementation |
|---|---|
| `IDialogHost` | `OverlayDialogHost` — a page has no windows |
| `ICapabilityService` | `OpenLink`, `Clipboard`, `PickFiles`, `Notifications`; not every capability is present |
| `INotificationService` | `WebNotificationService` over the Notification API; lives while the tab is open |
| `IWindowPlacementStore` | `WebWindowPlacementStore` over `localStorage` |
| `IBackRouter` | `WebBackRouter`: the same chain behind the back button of the tab |
| `IWebStorage` | `localStorage` as key-value storage |
| `IAppStorage` / `ISettingsStore` | `localStorage`, a prefix per root |
| `ISecureStore` | AES-GCM with a WebCrypto key in IndexedDB, secure context only; otherwise `IsSupported` = `false` |
| `IMediaBlobStore` | no-op: `IsSupported` = `false`, a write answers `false` |
| `IBackgroundSession` | no-op |
| `IShareService` | `navigator.share`; needs a secure context and a user gesture, else `Declined` |
| `IPhotoService` | `<input type="file" accept="image/*" capture>` |
| `IConnectivityService` | `navigator.onLine` plus the `online`/`offline` events |
| `IWindowService` | `IsSupported` = `false`, `NotSupportedException` |

## Trimming

The generator writes `DynamicDependency` for every `[View]` type. A view resolved by the `FooViewModel` → `FooView`
convention is invisible to the compiler: mark it with `[View]`. The same applies to settings serialization —
pass an `AppJsonContext`.

## Content policy

The JavaScript module is compiled into the package and imported as a `data:` URL. A content policy that forbids
`data:` in `script-src` needs its own bridge.

## Build and run

```bash
dotnet workload install wasm-tools
dotnet run --project samples/AvaloniaWeb          # serves the sample
dotnet publish samples/AvaloniaWeb/AvaloniaWeb.csproj -c Release
# bin/Release/net10.0-browser/publish/wwwroot
```

## Traps

- `dotnet build` of a solution that contains the browser head fails without `wasm-tools`; the desktop-only build
  needs `--no-mobile` or a project-level build.
- `crypto.subtle` exists only in a secure context (HTTPS or localhost). On plain HTTP `ISecureStore` reports
  `IsSupported` = `false`; do not treat that as a broken store.
- A full `localStorage` quota makes a write answer `false`; it does not throw.
- Notifications do not outlive the tab.
