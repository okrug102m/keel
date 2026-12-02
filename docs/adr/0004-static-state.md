# ADR 0004: Static state is configuration, immutable metadata, or weak

- Status: accepted
- Date: 2026-11-26
- Scope: `src/Keel`, `src/Keel.Avalonia`, and the platform heads

## Decision

No static field may retain an activity, a view model, a window, a dispatcher, or a task source after its
owner is gone. A static is one of these four kinds:

1. **Immutable metadata.** Avalonia property registrations, `CompositeFormat` templates, `SearchValues`,
   resource managers, and the empty/singleton tables. They are initialized once and never change.
2. **Application-lifetime configuration.** `KeelRuntime.ErrorText`, `UnhandledError`, `ApplicationName`,
   `TimeProvider`, `RaisePortEventsOnUiThread`, and the platform singletons that wrap a process-wide native
   handle or JavaScript page. They are assigned at startup and documented as such.
3. **Weak or bounded cache.** The key cannot keep the owner alive, or the collection has a hard upper bound
   and a clear path.
4. **Leak.** None. A new static that does not fit 1–3 needs an ADR and a lifecycle owner.

## Inventory

| Static | Kind | Why it is safe |
| --- | --- | --- |
| Avalonia `StyledProperty` / `AttachedProperty` fields | immutable metadata | Registered once by the type; no owner objects |
| `CompositeFormat`, `SearchValues`, `ResourceManager` | immutable metadata | Read-only after type initialization |
| `NoViews`, `NoRoutes`, `NoDialogs`, `TypeFactory`, reference comparers | immutable metadata | One stateless instance; no application data |
| `KeelRuntime` properties | application-lifetime configuration | Set at startup; reads are lock-free by contract |
| `ScreenOwnership.Owners` | weak cache | `ConditionalWeakTable`; `NavigationLifetime.Release` removes the entry |
| `CompareWithAttribute.Cache` | weak cache | `ConditionalWeakTable<Type, ...>`; the key is the model type, the value is metadata |
| `UiThreadGuard.Reported` | bounded cache | At most 1024 member names; `Reset` clears it; no object references |
| `ViewLocator.Cache` | bounded, obsolete | One `Type` key per view model type; `ViewLocator` is `[Obsolete]` and leaves in v6 |
| `WebCryptoSecretProtector.InteropWebCryptoPage.Instance` | application-lifetime | One browser interop page, no application object |
| `MacKeychainSecretStore.Native` | application-lifetime | `Lazy` native handles owned by the process |
| `AndroidBackgroundSessionBridge._session` | weak reference | A strong field would retain the activity; the session owns the activity |
| `AndroidBackgroundSessionBridge._service` | application-lifetime | System service object; `OnDestroy` calls `DetachService` |

`MessageSubscriptions` used to keep a `ConcurrentDictionary<Type, bool>` of closure types. It was removed:
the closure check runs once when a subscription is created, so the cache bought nothing and could grow with
dynamically generated types. `ViewLocator.Cache` is intentionally not expanded; it disappears with the type
in v6.

## Consequences

- A head may hand an activity or a window to a service without that service becoming a second owner.
- The leak tests in `tests/Keel.Tests/Quality` and `tests/Keel.Avalonia.Tests/Quality` cover navigation,
  dialogs, overlays and windows; a static that retains one of them fails the collection assertion.
- `UiThreadGuard.Reported` may forget an old member name after 1024 entries; a repeated violation can be
  reported again, which is preferable to unbounded growth.
- A new application-wide cache must state its bound or use a weak key in this ADR before it is added.
