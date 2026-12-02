# Android head

**Package:** `Keel.Avalonia.Android` (`net10.0-android`); add `Keel.Notifications.Android` for channels, actions,
inline reply and full-screen intents.
**Workload:** `android`; needs an Android SDK with the platform the workload expects (`ANDROID_HOME`) and JDK 21.
**Sample:** `samples/AvaloniaMobile` — deliberately outside `Keel.sln`, so the desktop build needs no Android SDK.

## Entry

```csharp
// AndroidApp.cs
[Application(Label = "MyApp")]
public class AndroidApp : AvaloniaAndroidApplication<App>
{
    public AndroidApp(nint javaReference, JniHandleOwnership transfer) : base(javaReference, transfer) { }
}

// MainActivity.cs
[Activity(Label = "MyApp", MainLauncher = true,
          Theme = "@android:style/Theme.Material.Light.NoActionBar",
          ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity
{
    public static MainActivity? Current { get; private set; }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        Current = this;                 // the container is built inside base.OnCreate
        base.OnCreate(savedInstanceState);
    }
}
```

`App` stays a `ConfigurableApplication`; on a phone the lifetime is `ISingleViewApplicationLifetime` and the root
is `views:ApplicationRoot Content="{Binding Current}"`.

## DI

```csharp
protected override void ConfigureServices(IServiceCollection services)
{
    services.AddKeelAndroid(MainActivity.Current!);
    services.Replace(ServiceDescriptor.Singleton<IDialogHost, OverlayDialogHost>());
}
```

`AddKeelAndroid(activity)` replaces `IPictureInPictureHost`, `INotificationService` and `IBackgroundSession` —
these three are forced, because they are bound to the activity, the tap delegate and the foreground service. The
order of `AddKeelAndroid` and `AddKeelAvalonia` does not matter: defaults carry a layer.

## Platform behaviour

| Concern | Android |
|---|---|
| Storage | `FilesDir` and `CacheDir`; settings JSON next to the files |
| Secrets | AES-GCM with a key of the Android Keystore |
| Notifications | `NotificationManager`; runtime permission since Android 13; `HandleIntent(Intent)` for the tap |
| PiP | `PictureInPictureParams` + `EnterPictureInPictureMode`; `TryEnter` returns `false` when the activity cannot enter |
| Background session | foreground service with a permanent low-importance notification |
| Connectivity | default network must be validated (`NET_CAPABILITY_VALIDATED`) |
| Share | `ACTION_SEND`; a file goes through `FileProvider` |
| Photo | `ACTION_IMAGE_CAPTURE` with a `FileProvider` URI |
| Windows | `IsSupported` = `false`, `NotSupportedException` — use `OverlayDialogHost` |

## Manifest

```xml
<uses-permission android:name="android.permission.POST_NOTIFICATIONS" />
<uses-permission android:name="android.permission.USE_FULL_SCREEN_INTENT" />
<uses-permission android:name="android.permission.FOREGROUND_SERVICE" />
<!-- a service type per kind of work: dataSync, mediaPlayback, camera, microphone ... -->
<service android:name="..." android:foregroundServiceType="dataSync" />
```

Cleartext HTTP is forbidden since Android 9: `android:usesCleartextTraffic="true"` or a `network_security_config`
is required for plain HTTP and for gRPC over h2c. A `FileProvider` needs its `<provider>` entry and `file_paths`.

## Build and run

```bash
dotnet workload install android
dotnet build samples/AvaloniaMobile/AvaloniaMobile.csproj -c Release
# bin/Release/net10.0-android/com.example.keelmobile-Signed.apk
```

## Traps

- `AddKeelAndroid(MainActivity.Current!)` before `base.OnCreate` sees `null`. Capture `Current` first, call the base,
  or pass the activity from `OnCreate` after the base call.
- A notification tap that arrives while the app runs goes through `Activated`; a cold start through
  `TakeActivation` and `HandleIntent`.
- A foreground service without its `foregroundServiceType` and matching permission is killed by the platform.
- Clearing the app data removes the Keystore entry: the secret is lost, not corrupted.
