# Coverage ledger

Every section of the README at tag `v5.4.0` must map to a card or a platform file. From this skill directory,
`scripts/check-coverage.sh` verifies this mechanically: run it against the Keel repository before a release.

| README section | Anchor | Reference | Platforms |
|---|---|---|---|
| Install | `#install` | `features/01-hosting-di-startup.md`, `platforms/*` | all |
| First screen | `#first-screen` | `features/01-hosting-di-startup.md` | all |
| View model and view | `#view-model-and-view` | `features/01-hosting-di-startup.md`, `features/02-change-notification.md` | all |
| Typical tasks | `#typical-tasks` | `features/02`–`features/06` | all |
| Change notification | `#change-notification` | `features/02-change-notification.md` | all |
| Commands | `#commands` | `features/03-commands.md` | all |
| Validation | `#validation` | `features/04-validation.md` | all |
| Collections | `#collections` | `features/05-collections.md` | all |
| Busy state, errors and background work | `#busy-state-errors-and-background-work` | `features/06-busy-errors-background.md` | all |
| Navigation | `#navigation` | `features/07-navigation-fragments.md` | all |
| Fragments | `#fragments` | `features/07-navigation-fragments.md` | all |
| Message channel | `#message-channel` | `features/11-messaging.md` | all |
| Dialogs | `#dialogs` | `features/08-dialogs.md` | all |
| Windows | `#windows` | `features/09-windows.md` | desktop; ✖ mobile/web |
| Storage and settings | `#storage-and-settings` | `features/12-storage-secrets.md` | all except bare core |
| Application folders | `#application-folders` | `features/12-storage-secrets.md` | desktop, mobile, web |
| Secrets | `#secrets` | `features/12-storage-secrets.md` | desktop ✅, mobile ✅, web ◐ |
| Media cache | `#media-cache` | `features/13-media.md` | desktop/mobile ✅, web ◐ |
| Overlays | `#overlays` | `features/10-overlays-pip.md` | all |
| Notifications | `#notifications` | `features/14-notifications.md` | Android/iOS/Web ✅, desktop ◐ |
| Permissions | `#permissions` | `features/14-notifications.md` | desktop ✅, Android/iOS ✅, web ◐ |
| Rich notifications on Android | `#rich-notifications-on-android` | `features/14-notifications.md` | Android only |
| What the application can do | `#what-the-application-can-do` | `features/17-share-photo.md` | all heads |
| Sharing and a photo | `#sharing-and-a-photo` | `features/17-share-photo.md` | Android/Web ✅, desktop/iOS ◐ |
| Background session | `#background-session` | `features/15-background-session.md` | Android only |
| Android: the manifest | `#android-the-manifest` | `platforms/android.md` | Android |
| Android: what the system refuses | `#android-what-the-system-refuses` | `platforms/android.md` | Android |
| Checking the service on a device | `#checking-the-service-on-a-device` | `platforms/android.md` | Android |
| Connectivity | `#connectivity` | `features/16-connectivity.md` | all |
| Controls | `#controls` | `features/18-controls-layout.md` | Avalonia layer |
| A form row | `#a-form-row` | `features/18-controls-layout.md`, `features/04-validation.md` | Avalonia layer |
| Behaviors, triggers, converters | `#behaviors-triggers-converters` | `features/19-behaviors-triggers-converters.md` | Avalonia layer |
| Adaptive layout | `#adaptive-layout` | `features/18-controls-layout.md` | Avalonia layer |
| Threading | `#threading` | `features/20-threading.md` | all |
| Modules and view binding | `#modules-and-view-binding` | `features/23-modules-view-binding.md` | all; `KeyContent` needs Avalonia |
| Dependency injection | `#dependency-injection` | `features/01-hosting-di-startup.md` | all |
| Startup settings | `#startup-settings` | `features/01-hosting-di-startup.md` | all |
| Design-time data | `#design-time-data` | `features/01-hosting-di-startup.md` | Avalonia layer |
| Testing | `#testing` | `features/21-testing.md` | any OS |
| Trimming and NativeAOT | `#trimming-and-nativeaot` | `features/22-trimming-aot.md` | all |
| Android and iOS | `#android-and-ios` | `platforms/android.md`, `platforms/ios.md` | Android, iOS |
| Web | `#web` | `platforms/web.md` | Web |
| Samples and building | `#samples-and-building` | `build-and-test.md` | all |
| Contents | `#contents` | this file | — |
| License | `#license` | not part of the skill (MIT, see the repository) | — |

## Platform coverage

| Platform | File | Verified by |
|---|---|---|
| Desktop (Windows, Linux, macOS) | `platforms/desktop.md` | CI build + tests on Ubuntu; Windows/macOS paths are not covered by CI |
| Android | `platforms/android.md` | CI packs the packages; `samples/AvaloniaMobile` builds with the workload |
| iOS | `platforms/ios.md` | CI packs the package on macOS; **no sample in the repository** |
| Web | `platforms/web.md` | CI packs desktop + web; `samples/AvaloniaWeb` runs |
| Bare core | `matrix.md` (Core column) | core tests on any OS |

Known gap: iOS has no compiling sample. The iOS card is derived from the package source and the README; say so when
reporting an iOS task.
