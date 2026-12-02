# Notifications and permissions

**Use when** showing a system notification, asking for a permission, handling a notification tap, or building
Android channels/actions/inline reply.

**README:** `#notifications`, `#permissions`, `#rich-notifications-on-android`.

## Replace

```csharp
if (!await _notifications.RequestPermissionAsync(token)) return;   // refusal is not an error

await _notifications.ShowAsync(
    new NotificationMessage("chat.42", "Ann", "Are you there?", Payload: "chat/42"), token);

// tap that started the app (once) and taps while it runs
var activation = _notifications.TakeActivation();
_notifications.Activated += (_, e) => NavigateToChat(e.Payload);
```

| Member | Meaning |
|---|---|
| `IsSupported` | whether the head has system notifications |
| `RequestPermissionAsync` | asks once; a refusal reports `false` |
| `ShowAsync` | shows or replaces the notification with the same `Id` |
| `CancelAsync`, `CancelAllAsync` | remove one or all |
| `TakeActivation` / `Activated` | cold-start tap / running tap; `Payload` is the application's string |

- `IPermissionService`: camera, microphone, notifications. Desktop answers `Granted`; Android asks at runtime and
  answers through `HandleResult`; iOS uses AVFoundation and reports every refusal as `PermanentlyDenied`; Web uses
  the Permissions API (notifications only).
- Android: `POST_NOTIFICATIONS` in the manifest. `AndroidNotificationService.HandleIntent(Intent)` in
  `MainActivity.OnCreate` handles a cold start.
- Rich notifications (`Keel.Notifications.Android`): `AddKeelRichNotifications(services, activity)`,
  `IRichNotificationService`, `RichNotification`; channels, at most three actions, inline reply, progress,
  full-screen intent. Tap and payload use `keel.notification.id` / `keel.notification.payload`. Needs
  `USE_FULL_SCREEN_INTENT` and the user's grant on Android 14.

**Platforms:** Core ◐ (no-op), Desktop ◐ (`IsSupported` = `false`), Android ✅, iOS ✅, Web ✅ (while the tab is
open), rich model Android only.

**Sample:** `samples/AvaloniaApp/ViewModels/NotificationsViewModel.cs`, `Views/NotificationsView.axaml`;
`samples/AvaloniaMobile/ViewModels/MainViewModel.cs`.

**Traps:** showing without asking (silently dropped on Android 13+); expecting a window instead of a notification
on the desktop; parsing `Payload` inside the framework (it does not); a notification service replaced by the head,
so an application registration must come through `Replace` semantics.

**Verify:** a fake `INotificationService` test for the flow; a device check for the tap and the channel.
