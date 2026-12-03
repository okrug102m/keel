# Desktop head (Windows, Linux, macOS)

**Package:** `Keel.Avalonia` (`net10.0`). It carries the core, both generators and the Avalonia layer.
**Workload:** none. **Sample:** `samples/AvaloniaApp` (builds in CI on Ubuntu).

## Entry

```csharp
public partial class App : Keel.ConfigurableApplication
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();   // builds AppContainer and the scan
        this.UseKeelDataTemplates();

        var window = new MainWindow
        {
            DataContext = AppContainer!.GetRequiredService<MainWindowViewModel>()
        };

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = window;
    }

    protected override IKeelRegistration? Registration => Keel.Generated.KeelRegistration.Instance;

    protected override void ConfigureServices(IServiceCollection services) =>
        services.AddKeelAvalonia(options => options.ApplicationName = "MyApp");
}
```

The window is one `ContentControl` over `WindowViewModel.Current` or a `views:ApplicationRoot`, which also adds
overlays, the back request and the safe area.

## DI

`AddKeelAvalonia()` = `AddKeel()` + desktop services: `FileAppStorage`, `FileSettingsStore`, `FileMediaBlobStore`,
`ISecureStore`, desktop `IConnectivityService`, `NoopNotificationService`, `NoopBackgroundSession`,
`UnsupportedPictureInPictureHost`, `IDialogHost` as a window. A registration made by the application wins.

## Per-OS differences that matter

| Concern | Windows | Linux | macOS |
|---|---|---|---|
| Secure store | DPAPI (`System.Security.Cryptography.ProtectedData`) | `0600` file | Keychain |
| Settings folder | `%APPDATA%\<ApplicationName>` | `~/.config/<ApplicationName>` | `~/Library/Application Support/<ApplicationName>` |
| Window placement | application data; falls back to temp when the folder is empty or read-only | same fallback | same fallback |

`System.Security.Cryptography.ProtectedData` is a dependency of `Keel.Avalonia` and is Windows-only API. Never call
`ProtectedData` directly in a screen: use `ISecureStore`.

## What the desktop has that a phone does not

`IWindowService` (`IsSupported` = `true`, real windows, `RememberPlacement`), `TrayIcon`, window state, window
titles, `EnterKeyCommand`, `KeyGesture`, `PasteFiles`. No global hotkeys, no shell integration, no tray API inside
the framework.

## Build and run

```bash
dotnet build <app>.csproj
dotnet run --project <app>.csproj
dotnet <app>.dll --smoke          # demo shell only
dotnet <app>.dll --smoke=feed     # one route
```

## Traps

- `dotnet build` at the root of a multi-head solution also builds the browser head; that build does not need
  `wasm-tools`, but build the desktop project for a shorter feedback loop.
- `ApplicationName` must be a valid folder name: no separators, no `< > : " / \ | ? *`, no control characters.
  A bad value throws at startup.
- Keel reads only the folders of the current application; `%APPDATA%\Keel` and `%LOCALAPPDATA%\Keel` are not used.
