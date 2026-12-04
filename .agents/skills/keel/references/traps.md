# Traps

Symptom → cause → fix. Read this before a debugging session; most of these have cost hours already.

## Build

| Symptom | Cause | Fix |
|---|---|---|
| `NETSDK1045` / target framework not supported | .NET < 10 | install .NET 10 SDK; Keel 5.4.0 is `net10.0*` only |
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
| `FallbackView` appears | the view model has no pair in the generated table | add `[View]`, `Bind(...)`, or opt into `BindByName<T>()`, then rebuild |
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
| `FileLoadException` on `Microsoft.Extensions.*` | two different versions in the graph | align versions; the core depends only on `Abstractions` in 5.4.0 |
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

## Modules and view binding

| Symptom | Cause | Fix |
|---|---|---|
| `AddOrdersModule` is missing | assembly attribute name differs from the expected `Orders`, or the generated namespace was imported incorrectly | use `Keel.Generated.Orders.OrdersModuleExtensions.AddOrdersModule`, or `services.AddKeelModule<OrdersModule>()` |
| `CS7036`/module construction fails | the module class takes constructor dependencies | make the module parameterless; register dependencies in `builder.Services` |
| `KEEL070`–`KEEL074` | cycle, unknown dependency, duplicate module name, non-module type or constructor with parameters | fix the module graph; `DependsOn` only names modules in the same assembly |
| `KEEL075` at startup | the same route comes from the application and a module, or from two modules | keep one owner; module tables compose but routes do not |
| `Route follows Screen(...) only` | `Route` was called after `Fragment`, `Dialog` or another non-screen call | call `Route` immediately after `Screen<T>()` or `Screen("key")` |
| A filter unexpectedly applies to the whole module | `UseFilter<T>()` followed `Screen("key")` or a fragment/dialog, which clears the typed screen | use `Screen<T>()` or `group.UseFilter<T>()` for a scoped filter |
| `KEEL063` | `Screen("key")`/`Fragment("key")` references an undeclared pair | add `[View(..., Key = "key")]` or `Bind("key", ...)` |
| `KEEL066` | the key names a fragment where a screen is required, or the reverse | use a separate key/pair with the correct role |
| `KEEL064` | two view models use one key | give each pair a unique key |
| `KeyContent` is empty | the slot is unfilled and no keyed pair is declared | fill it with `CreateFragment`/`SetFragment`, declare the pair, or accept an empty passive slot |
| `BindByName<T>()` gives `FallbackView` or throws | the convention found no unique `XView` in the same assembly | use `BindByName<T, TView>()` or `Bind("key", ...)`; the string form needs a full or unique short generated name |
| A second view binding throws | the same view model was bound twice without replacement | remove the duplicate; explicit pair wins over `[View]` over convention |

## Navigation and lifetime

| Symptom | Cause | Fix |
|---|---|---|
| `InvalidOperationException` from `Back()` | nothing below the current screen | bind enablement to `CanGoBack` or use `TryGoBack()` |
| A screen is destroyed when it should stay | `saveHistory: false` | pass `true` |
| A parameter is ignored | `NavigateToCached` applies it on creation only | remove the cached instance first |
| A cached screen is reused in another stack | one instance cannot belong to two stacks | use a fragment or two types |
| A guard does not run | the screen does not implement `INavigationGuard` | implement it on the screen, not the fragment |
