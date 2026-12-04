---
name: keel
license: MIT
metadata:
  version: 5.4.0
  packages: Keel.Avalonia, Keel.Avalonia.Android, Keel.Avalonia.iOS, Keel.Avalonia.Web, Keel.Notifications.Android
description: Use when the user asks to "build an app on Keel", "add Keel to a project", "migrate this Avalonia app to Keel", "use Keel.Avalonia", "set up a Keel Android head", "set up a Keel iOS head", "set up a Keel web head", "replace hand-written MVVM with Keel", or mentions Keel, Keel.Avalonia, Keel.Avalonia.Android, Keel.Avalonia.iOS, Keel.Avalonia.Web, Keel.Notifications.Android, ApplicationRoot, or Keel navigation. Covers every feature and every platform of Keel 5.4.0 on .NET 10.
---

# Keel 5.4.0

Keel is one MVVM framework with one version across its packages. A project references the package of its head and
gets the platform-neutral core, both source generators and the Avalonia layer inside it. The skill is pinned to
5.4.0: on any other version stop and say so.

The skill lives in this repository at `.agents/skills/keel`; it is not packed into the NuGet packages. Copy that
directory into the agent's skills directory. `metadata.version` must equal `build/Version.props`; from the
repository root `scripts/bump.sh` moves both, and from the skill directory `scripts/check-version.sh` fails when
they disagree. Never bump the skill on its own.

## Before writing code

1. Run `dotnet --version`. Requires 10.x. Every package targets `net10.0*`; nothing below .NET 10 works.
2. Detect the head from the target framework of the project:

   | Target framework | Package to add | Head |
   |---|---|---|
   | `net10.0` | `Keel.Avalonia` | Desktop (Windows, Linux, macOS) |
   | `net10.0-android` | `Keel.Avalonia.Android` (+ `Keel.Notifications.Android` for rich) | Android |
   | `net10.0-ios` | `Keel.Avalonia.iOS` | iOS |
   | `net10.0-browser` | `Keel.Avalonia.Web` | Web |

3. Check `dotnet list package` for `Keel.Avalonia`. It must be 5.4.0. Any other version: report the mismatch and
   do not apply this skill.
4. Check workloads: `android` for Android and `ios` for iOS. `wasm-tools` is not needed for a Web build or pack;
   install it only when publishing the Web head with native/AOT assets. Desktop needs none.
5. Build the project, never the whole solution of a multi-head application. A repository-level `dotnet build`
   also compiles `samples/AvaloniaWeb`; that is slower, not a workload failure.

If a gate fails, report it before changing code. A wrong gate wastes more time than any missing feature.

## Workflow

1. **Inventory the hand-written code.** From this skill directory, run `scripts/keel-audit.sh <project-dir>`. It
   lists compiler breaks against 5.4.0, manual `INotifyPropertyChanged`, `{Binding}` without `x:DataType`,
   hand-written navigation calls and missing packages. Treat its output as the task list.
2. **Pick the card** from the routing table below. Read only that card, not the whole skill.
3. **Read the source, not a summary.** Each card names the README anchor at tag `v5.4.0` and the sample files
   that compile in CI. For exact signatures read `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` of the
   matching package at the same tag. Precedence: signatures → `PublicAPI.*.txt`; behavior → the card; overview →
   README.
4. **Rewrite one module at a time.** Replace the hand-written mechanism with the framework port or attribute; do
   not wrap a Keel type in a custom abstraction.
5. **Wire the composition root.** `ConfigurableApplication`, `UseKeelDataTemplates()`, `Registration` and
   `ConfigureServices` for the head; `AddKeel*` for the platform ports. A registration the application makes
   itself always wins over a Keel default.
6. **Verify.** Build the project, run the tests, run the sample smoke route. Report the actual command output.

## Routing table

| The task | Read |
|---|---|
| Install, `App.axaml.cs`, DI, startup settings, design-time data, screens registration | `references/features/01-hosting-di-startup.md` |
| Modules, `AddKeelModule`, `MapGroup`, filters, `BindByName`, keyed pairs | `references/features/23-modules-view-binding.md` |
| Replace manual `INotifyPropertyChanged`, `[Observable]`, `[Notifies]`, `[DependsOn]` | `references/features/02-change-notification.md` |
| `ICommand` by hand, `[Command]`, async commands, cancel, `CanExecute` | `references/features/03-commands.md` |
| Data annotations, `ValidatableBase`, `Field`, `[CompareWith]`, `RequiresValid` | `references/features/04-validation.md` |
| `ObservableCollection` plumbing, `AddRange`, `PagedSource`, `PagedList`, `SyncBy`, `Batch` | `references/features/05-collections.md` |
| `IsBusy`/`Error` flags, `AsyncContent`, fire-and-forget, debounce, throttle, latest-wins | `references/features/06-busy-errors-background.md` |
| Screen stack, parameters, results, back, cached screens, guards, nested stacks | `references/features/07-navigation-fragments.md` |
| Fragments, keyed and typed parts, `MasterDetail` | `references/features/07-navigation-fragments.md` |
| Modal dialog with a result, dialog host, dialog on a phone | `references/features/08-dialogs.md` |
| Separate window, placement, `ShowDialogAsync`, window on a phone | `references/features/09-windows.md` |
| Layer over the screen, corner layer, full screen ↔ PiP, system PiP | `references/features/10-overlays-pip.md` |
| Events between screens, `[MessageHandler]`, request/response, `[Publishes]` | `references/features/11-messaging.md` |
| Files, settings, secret storage, application folders | `references/features/12-storage-secrets.md` |
| Downloaded media cache, byte budget, LRU | `references/features/13-media.md` |
| System notifications, permissions, channels, actions, reply | `references/features/14-notifications.md` |
| Keep the process alive during a call, sync or upload | `references/features/15-background-session.md` |
| Online/offline indicator, network change subscription | `references/features/16-connectivity.md` |
| Share text/link/file, take a photo, capability-driven UI | `references/features/17-share-photo.md` |
| `ApplicationRoot`, `BusyHost`, `AsyncContent`, `PagedList`, `EmptyState`, `Field`, adaptive layout, attached properties | `references/features/18-controls-layout.md` |
| Behaviors, triggers, converters in XAML | `references/features/19-behaviors-triggers-converters.md` |
| UI thread, dispatcher, `SetProperty` off-thread | `references/features/20-threading.md` |
| View model tests without a window, headless Avalonia | `references/features/21-testing.md` |
| Trimming, NativeAOT, reflection, generated registration | `references/features/22-trimming-aot.md` |
| Desktop wiring and per-OS differences | `references/platforms/desktop.md` |
| Android manifest, activity, back, PiP, notifications, cleartext | `references/platforms/android.md` |
| iOS entry, `Info.plist`, Keychain, PiP, what is missing | `references/platforms/ios.md` |
| Web entry, ports of a page, `localStorage`, `crypto.subtle`, trimming | `references/platforms/web.md` |
| Which feature exists on which platform | `references/matrix.md` |
| Symptom → cause → fix | `references/traps.md` |
| Code that fights the generated API | `references/do-not-write.md` |
| Commands, CI, packaging, smoke routes | `references/build-and-test.md` |

## Modules, groups, filters and view binding

Read `references/features/23-modules-view-binding.md` before writing any of this.

- Use a module when an assembly owns screens, fragments, dialogs and services and the host should not enumerate
  them. Use the application `Registration` for a small app that has no module boundary.
- `[assembly: KeelModule("Orders")]` generates `Keel.Generated.Orders.OrdersModuleExtensions.AddOrdersModule`;
  call that or `services.AddKeelModule<OrdersModule>()`. Do not use `AddKeel(assemblies)` in a module-based app:
  it does not compose the module tables. A second add is a no-op.
- The module class is public and parameterless: `Configure(IKeelModuleBuilder)` runs before the provider exists,
  so services go through `builder.Services`. `DependsOn` names another module in the same assembly and is
  configured first.
- `IKeelModuleBuilder` is fluent: `Services`, `Screen<T>()`, `Fragment<T>()`, `Dialog<T, TResult>()`,
  `Overlay<T, TResult>()`, `Screen("key")`, `Fragment("key")`, `Route`, `MapGroup`, `UseFilter`.
- `MapGroup("admin", group => group.Screen<DashboardViewModel>("dashboard"))` opens the screen as
  `admin/dashboard`; `Screen<T>()` without a string uses the group prefix itself. `Route` always follows
  `Screen(...)`.
- `UseFilter<T>()` after `Screen<T>()` is a screen filter; after `Screen("key")` or `Fragment(...)` it is a
  module-wide filter because those methods clear the typed-screen state. Use `Screen<T>()` or a group filter
  when the intent is one screen. A filter that does not call `next` keeps the current screen and stack.
- `BindByName<TViewModel>()` is the generated `XViewModel -> XView` convention; `BindByName<TViewModel, TView>()`
  and `Bind("key", typeof(ViewModel), typeof(View))` are explicit pairs; `BindByName("Full.Name")` uses the
  generated name table. Priority: explicit pair > `[View]` > convention. A second binding without replacement
  is an error.
- A key is only a view-model/view key, never a route or a module name. `Screen("key")` and `Fragment("key")` are
  explicit references and fail when the key is missing. `KeyContent Key="key"` is passive: an unused slot is
  valid, and `CreateFragment`/`SetFragment` fills it with priority.
- Route, dialog, view and keyed-view tables compose: the application is asked first, then module tables in
  reverse registration order. A duplicate route across sources is `KEEL075`; module graph errors are
  `KEEL070`–`KEEL074`; key errors are `KEEL063`, `KEEL064`, `KEEL066`.

## Non-negotiables

- **No reimplementation.** If Keel has a port or an attribute for the job, use it. Do not keep a hand-written
  `INotifyPropertyChanged`, navigation stack, dialog callback, busy flag, cache or permission wrapper next to it.
- **Do not invent API.** Every type and member named in a card exists in 5.4.0. When a signature is uncertain,
  grep `PublicAPI.Unshipped.txt` first — `PublicAPI.Shipped.txt` second.
- **Do not promise a feature the head lacks.** "Windows do not exist on a phone", the media cache is a no-op on
  Web, background sessions are Android-only. Check `references/matrix.md` before proposing a design.
- **Do not copy the README into code comments or into a wrapper.** Link the README anchor instead.
- **Do not use the internal wiki host.** Any link of the form `192.168.31.136:3000` points into a private network;
  public consumers cannot open it. Use `https://github.com/okrug102m/keel` URLs only.
- **Do not write code that relies on reflection for views, screens or settings.** `[View]`, the generated
  registration and an application-provided `JsonSerializerContext` exist because trimming and NativeAOT break
  reflection first; `AppJsonContext` in the examples is user code, not a Keel type.

## Verify

- `dotnet build <project>` — the project, not the solution.
- `dotnet test` for the test project; with `Keel.Testing` sources, use `TestServices.Build` and
  `RecordingUiDispatcher.RunPending()` (see `21-testing.md`).
- Desktop smoke: `dotnet <app>.dll --smoke` or `--smoke=<route>` for an application built on the demo shell.
- Web: `dotnet run --project <web-project>` and open the page.
- Android: `dotnet build <android-project> -c Release`; the APK appears under `bin/Release/net10.0-android/`.
- iOS: builds only on macOS with the `ios` workload. Never claim an iOS build passed on another OS.
- Report the command and its output. A green build of another project proves nothing about this one.

## Resources

Paths below are relative to this skill directory.

- `references/matrix.md` — every feature × every platform, with the card and README anchor.
- `references/platforms/` — one file per head: package, entry point, DI, manifest, build, limits.
- `references/features/` — one card per feature area.
- `references/traps.md` — known failures and their fixes.
- `references/do-not-write.md` — anti-patterns and the API to use instead.
- `references/build-and-test.md` — commands, CI shape, smoke routes, packaging.
- `references/coverage.md` — the completeness ledger: every README section mapped to a card and every platform.
- `scripts/keel-audit.sh` — read-only audit of a consumer project.
- `scripts/check-coverage.sh` — verifies that no README section is left without a card.
- `scripts/check-version.sh` — fails when the skill version and `build/Version.props` disagree.
