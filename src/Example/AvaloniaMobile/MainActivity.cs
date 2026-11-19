using Android.Content;
using Android.Content.PM;
using Avalonia.Android;
using Keel.Abstractions;
using Keel.Services;

namespace AvaloniaMobile;

/// <summary>
/// The only activity of the head: it starts the Avalonia single view and forwards what the notification and
/// permission ports need — the intent the application was opened with and the answer to the permission dialog.
/// </summary>
[Activity(
  Label = "Keel",
  MainLauncher = true,
  ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode,
  Theme = "@android:style/Theme.Material.Light.NoActionBar")]
public class MainActivity : AvaloniaMainActivity
{
    private AndroidNotificationService? _notifications;
    private AndroidPermissionService? _permissions;

    /// <summary>
    /// Activity that is running now; the container of the application is built inside <c>OnCreate</c> and the
    /// mobile ports need the activity at that moment.
    /// </summary>
    public static MainActivity? Current { get; private set; }

    /// <inheritdoc />
    protected override void OnCreate(Android.OS.Bundle? savedInstanceState)
    {
        Current = this;

        base.OnCreate(savedInstanceState);

        if (Avalonia.Application.Current is App { AppContainer: { } services })
        {
            _notifications = services.GetService(typeof(INotificationService)) as AndroidNotificationService;
            _permissions = services.GetService(typeof(IPermissionService)) as AndroidPermissionService;
            _notifications?.HandleIntent(Intent);
        }
    }

    /// <inheritdoc />
    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);

        _notifications?.HandleIntent(intent);
    }

    /// <inheritdoc />
    public override void OnRequestPermissionsResult(
      int requestCode,
      string[] permissions,
      Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);

        // Each port recognizes its own request code, so one answer reaches exactly one of them.
        if (_permissions?.HandleResult(requestCode, grantResults) != true)
        {
            _notifications?.OnPermissionResult(grantResults.Length > 0 && grantResults[0] == Permission.Granted);
        }
    }
}
