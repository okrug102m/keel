# Feature matrix — Keel 5.4.0

Every feature against every platform. Read the row before promising a design; read the card before writing code.

Legend: **✅** works · **◐** present but a no-op or a stub (`IsSupported` = `false`) · **✖** absent or throws ·
**—** not applicable without the Avalonia layer.

README anchors are relative to
`https://github.com/okrug102m/keel/blob/v5.4.0/README.md#`.

| Feature | Card | Core | Desktop | Android | iOS | Web | Notes |
|---|---|:-:|:-:|:-:|:-:|:-:|---|
| Hosting, application root, screens registration | `features/01-hosting-di-startup.md` | — | ✅ | ✅ | ✅ | ✅ | `ConfigurableApplication` + `AddKeel*`; `#first-screen`, `#dependency-injection` |
| Change notification, `[Observable]`, `[Notifies]`, `[DependsOn]` | `features/02-change-notification.md` | ✅ | ✅ | ✅ | ✅ | ✅ | generator, no reflection; `#change-notification` |
| Commands, async, cancel, `CanExecute`, `[Publishes]` | `features/03-commands.md` | ✅ | ✅ | ✅ | ✅ | ✅ | `#commands` |
| Validation, `Field`, `[CompareWith]`, `RequiresValid` | `features/04-validation.md` | ✅ | ✅ | ✅ | ✅ | ✅ | `Field` is in the Avalonia layer; `#validation` |
| Collections, `PagedSource`, `PagedList`, `SyncBy`, `Batch()` | `features/05-collections.md` | ✅ | ✅ | ✅ | ✅ | ✅ | `PagedList` is in the Avalonia layer; `#collections` |
| Busy state, errors, debounce, throttle, latest-wins, `AsyncContent` | `features/06-busy-errors-background.md` | ✅ | ✅ | ✅ | ✅ | ✅ | `AsyncContent` is in the Avalonia layer; `#busy-state-errors-and-background-work` |
| Navigation stack, params, results, back, cached, guards | `features/07-navigation-fragments.md` | ✅ | ✅ | ✅ | ✅ | ✅ | `#navigation` |
| Nested stacks (`CreateScope`), `NavigationHost` | `features/07-navigation-fragments.md` | ✅ | ✅ | ✅ | ✅ | ✅ | `#navigation` |
| Fragments: typed and keyed, `TypeContent`, `KeyContent` | `features/07-navigation-fragments.md` | ✅ | ✅ | ✅ | ✅ | ✅ | `#fragments` |
| `MasterDetail`, `TryGoBack` | `features/07-navigation-fragments.md` | — | ✅ | ✅ | ✅ | ✅ | `#fragments` |
| Modules, `AddKeelModule`, `DependsOn`, `MapGroup`, filters | `features/23-modules-view-binding.md` | ✅ | ✅ | ✅ | ✅ | ✅ | `#modules-and-view-binding` |
| `BindByName`, keyed pairs, `KeyContent` | `features/23-modules-view-binding.md` | ✅ | ✅ | ✅ | ✅ | ✅ | `#modules-and-view-binding`; `KeyContent` is Avalonia |
| Dialogs with a typed result | `features/08-dialogs.md` | ✅ | ✅ | ✅ | ✅ | ✅ | window host on desktop, `OverlayDialogHost` elsewhere; `#dialogs` |
| Windows, placement, `ShowDialogAsync`, `OpenWindows` | `features/09-windows.md` | ✅ | ✅ | ✖ | ✖ | ✖ | `IsSupported` = `false`, `NotSupportedException` off desktop; `#windows` |
| Overlays, placements, `Update`, `CloseTop`, backdrop | `features/10-overlays-pip.md` | ✅ | ✅ | ✅ | ✅ | ✅ | `#overlays` |
| System PiP | `features/10-overlays-pip.md` | ◐ | ◐ | ✅ | ◐ | ✖ | iOS: video call only; Web: no system PiP; `#overlays` |
| Messenger, `[MessageHandler]`, request/response | `features/11-messaging.md` | ✅ | ✅ | ✅ | ✅ | ✅ | `#message-channel` |
| Storage, settings, application folders | `features/12-storage-secrets.md` | ✖ | ✅ | ✅ | ✅ | ✅ | Web: `localStorage`, no folders; `#storage-and-settings` |
| Secrets (`ISecureStore`) | `features/12-storage-secrets.md` | ◐ | ✅ | ✅ | ✅ | ◐ | Web needs a secure context and `crypto.subtle`; `#secrets` |
| Media cache | `features/13-media.md` | ◐ | ✅ | ✅ | ✅ | ◐ | Web is a no-op; `#media-cache` |
| Notifications | `features/14-notifications.md` | ◐ | ◐ | ✅ | ✅ | ✅ | Desktop `IsSupported` = `false`; `#notifications` |
| Rich Android notifications | `features/14-notifications.md` | ✖ | ✖ | ✅ | ✖ | ✖ | `Keel.Notifications.Android`; `#rich-notifications-on-android` |
| Permissions | `features/14-notifications.md` | ◐ | ◐ | ✅ | ✅ | ◐ | Desktop answers `Granted`; `#permissions` |
| Background session | `features/15-background-session.md` | ◐ | ◐ | ✅ | ◐ | ◐ | Android foreground service only; `#background-session` |
| Connectivity | `features/16-connectivity.md` | ◐ | ✅ | ✅ | ✅ | ✅ | Core is a no-op with `IsOnline` = `true`; `#connectivity` |
| Share | `features/17-share-photo.md` | ◐ | ◐ | ✅ | ◐ | ✅ | Android `ACTION_SEND`, web `navigator.share`; `#sharing-and-a-photo` |
| Photo | `features/17-share-photo.md` | ◐ | ◐ | ✅ | ◐ | ✅ | Android camera, web file input; `#sharing-and-a-photo` |
| Capabilities (`ICapabilityService`, `VisibleWhen.Capability`) | `features/17-share-photo.md` | — | ✅ | ✅ | ✅ | ◐ | Web answers for a subset; `#what-the-application-can-do` |
| Controls: `ApplicationRoot`, `BusyHost`, `AsyncContent`, `PagedList`, `EmptyState`, `Field`, `NativeSurface` | `features/18-controls-layout.md` | — | ✅ | ✅ | ✅ | ✅ | `#controls` |
| Adaptive layout, `ResponsiveContent`, `VisibleWhen.Class` | `features/18-controls-layout.md` | — | ✅ | ✅ | ✅ | ✅ | `#adaptive-layout` |
| Behaviors, triggers, converters | `features/19-behaviors-triggers-converters.md` | — | ✅ | ✅ | ✅ | ✅ | `#behaviors-triggers-converters` |
| Threading, `IUiDispatcher`, `UiThreadGuard` | `features/20-threading.md` | ✅ | ✅ | ✅ | ✅ | ✅ | `#threading` |
| Testing (`Keel.Testing`, headless Avalonia) | `features/21-testing.md` | ✅ | — | — | — | — | project in the Keel repo, not a package; `#testing` |
| Trimming, NativeAOT, generated registration | `features/22-trimming-aot.md` | ✅ | ✅ | ✅ | ✅ | ✅ | `#trimming-and-nativeaot` |
| `[DesignData]` | `features/01-hosting-di-startup.md` | — | ✅ | ✅ | ✅ | ✅ | `#design-time-data` |
| Startup settings (`KeelOptions`, `KeelRuntime`) | `features/01-hosting-di-startup.md` | ✅ | ✅ | ✅ | ✅ | ✅ | `#startup-settings` |

## How to read the cells

- **Windows ✖ on mobile/web** is not a gap to work around. Use `OverlayDialogHost` and an overlay; the framework
  names the replacement in the exception message.
- **◐ means the port exists and every call is safe.** `IsSupported` tells whether it means anything; a write
  answers `false`, a read answers `null`, and nothing throws.
- **A missing port is never an invitation to write a platform service inside a screen.** Register your own
  implementation of the port in the composition root; an application registration always wins over a Keel default.
