# iOS head

**Package:** `Keel.Avalonia.iOS` (`net10.0-ios`). **Workload:** `ios`. **Build host:** macOS only.
**Sample:** none in the repository. The package source is `src/Keel.Avalonia.iOS`; CI only packs the package on a
macOS runner. Treat iOS wiring as the least verified part of this skill and say so when reporting.

## Entry

A standard Avalonia iOS host: `AppDelegate`/`SceneDelegate` from the Avalonia template, `App` is the same
`ConfigurableApplication`, and the lifetime is `ISingleViewApplicationLifetime`:

```csharp
public partial class App : Keel.ConfigurableApplication
{
    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddKeelIos();                              // notifications, permissions, Keychain
        // With system PiP for a video call, pass the player layer:
        // services.AddKeelIos(() => callView.PlayerLayer);
        services.Replace(ServiceDescriptor.Singleton<IDialogHost, OverlayDialogHost>());
    }

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();
        this.UseKeelDataTemplates();

        if (ApplicationLifetime is ISingleViewApplicationLifetime single)
            single.MainView = new MainView { DataContext = AppContainer!.GetRequiredService<MainViewModel>() };
    }
}
```

`AddKeelIos()` registers `IosNotificationService`, `IosPermissionService` over it and `IosKeychainSecretStore`.
`AddKeelIos(Func<AVPlayerLayer?>)` additionally replaces the PiP stub. Both belong to the head; `AddKeelAvalonia`
or `AddKeel*` order does not matter.

## Info.plist

| Key | When |
|---|---|
| `NSMicrophoneUsageDescription` | any audio capture; without it the app terminates on the first request |
| `NSCameraUsageDescription` | camera or video capture |
| `UIBackgroundModes` (`audio`, `voip`, …) | only if the application itself needs it; Keel's `IBackgroundSession` is a no-op on iOS |

## Platform behaviour

| Concern | iOS |
|---|---|
| Storage | sandbox folders of the application; same JSON settings |
| Secrets | Keychain, generic password |
| Notifications | `UNUserNotificationCenter`; the permission is asked through the notification service |
| PiP | `AVPictureInPictureController` over an `AVPlayerLayer`; video only, an audio call reports `false` |
| Windows | `IsSupported` = `false`, use `OverlayDialogHost` |
| Background session | no-op (`IsSupported` = `false`) |
| Connectivity | the desktop implementation (link state through the platform events) |
| Share / Photo | no-op (`IsSupported` = `false`) |
| Permissions | AVFoundation for camera and microphone; every refusal is reported as `PermanentlyDenied` |

## What a phone does not have

`IWindowService`, tray, window titles, `EnterKeyCommand`, `KeyGesture`, `PasteFiles`. Back goes through
`IBackRouter`: overlay → nested stack → root stack.

## Build

```bash
dotnet workload install ios
dotnet build <ios-project>.csproj -c Release     # macOS only
```

## Traps

- Building on Linux or Windows fails before the first line of C#. Do not report an iOS build as "passing" from
  another OS; report "not built here, needs macOS".
- The PiP player layer must be the layer of a live video call; passing `null` keeps the stub and `TryEnter` answers
  `false`.
- A refused notification permission is permanent in the app's lifetime; do not loop the request.
