# Traps

Symptom → cause → fix. Read this before a debugging session; most of these have cost hours already.

## Build

| Symptom | Cause | Fix |
|---|---|---|
| `NETSDK1045` / target framework not supported | .NET < 10 | install .NET 10 SDK; Keel 5.3.0 is `net10.0*` only |
| `NETSDK1147` workload missing | `android` or `ios` not installed (Web `wasm-tools` only matters for native/AOT publish) | `dotnet workload install <name>` |
| Root build is slow and compiles the browser head | the solution contains a `net10.0-browser` project | build the project, or use `--no-mobile` in the Keel repo |
| `MSB4019` on `build/PublicApi.props` | a public-API props file not included in the clone | clone the tag, do not copy a partial tree |
| `NU1301`/401 on restore | a private feed in `NuGet.config` without credentials | use the repository `NuGet.config` (clear + nuget.org) |
| `NU1900` with `dotnet format analyzers --no-restore` | restore did not run | drop `--no-restore` once, or restore first |

## XAML and views

| Symptom | Cause | Fix |
|---|---|---|
| `AVLN2100` | `{Binding}` without `x:DataType` in a compiled-binding context | add `x:DataType` or use reflection bindings deliberately |
| A view is blank at runtime | view type trimmed or missing `[View]` | add `[View]`, rebuild |
| `FallbackView` appears | the view model has no `[View]` entry in `IViewTable` | add `[View]`, rebuild; there is no `FooViewModel` → `FooView` convention (`ViewLocator` was removed) |
| `StaticResource` not found | style is in a resource dictionary not merged | merge it in `App.axaml` |

## Generators and validation

| Symptom | Cause | Fix |
|---|---|---|
| `KEEL021` | `[Observable]` on a partial property with an initializer | use the field form: `[Observable] private string _name = "x";` |
| `KEEL033` | `[Notifies]`/`[DependsOn]` names a missing member | fix the name; it is a compile error on purpose |
| `KEEL034` | `[DependsOn]` names a plain field | turn it into a property or an observable source |
| `KEEL013` | `[Command(RequiresValid = true)]` on a type without `INotifyDataErrorInfo` | derive from `ValidatableBase` |
| `KEEL023` | a validation attribute on an `[Observable]` field | move it to the partial property |
| `KEEL035` | `[CompareWith]` unknown member | fix the name |
| `KEEL040` | `[DesignData]` factory is not static/parameterless/returning the type | fix the factory |
| `CA1863` | interpolated string passed where `CompositeFormat` is expected | use `CompositeFormat` / `KeelDiagnostics.ErrorMessages` |
| `CA1304` | culture-less `GetString` | pass `CultureInfo.CurrentUICulture` |

## Runtime

| Symptom | Cause | Fix |
|---|---|---|
| `FileLoadException` on `Microsoft.Extensions.*` | two different versions in the graph | align versions; the core depends only on `Abstractions` in 5.3.0 |
| `NotSupportedException` from `IWindowService` | no window system (phone, web) | `IsSupported` check + modal overlay |
| `InvalidOperationException` from `Publish` on the UI thread | the channel has an async handler | `PublishAsync` |
| Notifications never appear on Android 13+ | `POST_NOTIFICATIONS` not requested/granted | `RequestPermissionAsync` + manifest |
| Foreground service killed | no `foregroundServiceType`/permission in the manifest | declare the matching type |
| Android HTTP blocked | cleartext forbidden since Android 9 | `usesCleartextTraffic` or `network_security_config` |
| Secret lost after “clear data” | Android Keystore entry removed | expect `null`; re-authenticate |
| `ISecureStore.IsSupported` is `false` on Web | page is not a secure context (no `crypto.subtle`) | serve over HTTPS or localhost |
| `localStorage` write answers `false` | quota exhausted / private window | handle `false`, do not retry in a loop |
| iOS build impossible | not macOS | build on macOS; never claim a pass elsewhere |
| `OnCreatedAsync` failure leaves a screen | should not happen | navigation rolls back; if it does not, report the version and the hook |
| Leak-test failure after window close | last close still in the dispatcher queue | `AvaloniaTestHost.Relay()` before GC |

## Navigation and lifetime

| Symptom | Cause | Fix |
|---|---|---|
| `InvalidOperationException` from `Back()` | nothing below the current screen | bind enablement to `CanGoBack` or use `TryGoBack()` |
| A screen is destroyed when it should stay | `saveHistory: false` | pass `true` |
| A parameter is ignored | `NavigateToCached` applies it on creation only | remove the cached instance first |
| A cached screen is reused in another stack | one instance cannot belong to two stacks | use a fragment or two types |
| A guard does not run | the screen does not implement `INavigationGuard` | implement it on the screen, not the fragment |
