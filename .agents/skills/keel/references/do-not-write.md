# Do not write

Write against the generated API and the ports. These patterns either duplicate the framework or bypass a
contract.

## Anti-patterns

- `INotifyPropertyChanged` by hand on a screen, fragment, dialog or window (`BindableBase` does it).
- A navigation stack, a screen cache or a dialog callback on top of `INavigationService`/`IDialogService`.
- A busy flag and an error string next to `BusyState`.
- A hand-wired `BusyHost` + `EmptyState` + error panel next to `AsyncContent`.
- An `ItemsControl` with a `ScrollChanged` handler that calls `LoadMoreAsync` next to `PagedList`.
- A disk cache next to `IMediaBlobStore`.
- Any direct `File.*` call for application data next to `IAppStorage`.
- `Preferences`, `NSUserDefaults`, `SecureStorage`, `ProtectedData`, `localStorage` or `crypto.subtle` called
  from a screen; use the port.
- A service locator (`container.GetService` inside a view model) where constructor injection is possible.
- A second registration of a view model, fragment or view pair "for safety"; the generated registration and
  `Bind` table already cover it.
- A hand-written view lookup by key or class name; use `KeyContent`, `Screen("key")`, `Fragment("key")` or
  `BindByName`.
- Raising `PropertyChanged` or `CanExecuteChanged` by hand where a generated setter or `[DependsOn]` covers it.

## Prefer these APIs

- `ManagedObject.Messenger` — the scoped messenger without a constructor parameter.
- `[View]` + `UseKeelDataTemplates()` — the generated `IViewTable`; `BindByName` is the explicit opt-in name
  lookup.
- `[KeelModule]` + the generated `Add<Name>Module` — do not keep a parallel `AddKeel(assemblies)` path in a
  module-based app.
- `builder.Services` inside `IKeelModule.Configure` — do not inject services into the module constructor.
- `Screen("key")` / `Fragment("key")` for a declared pair — do not call `Bind` twice or treat a key as a route.
- `IOverlayHost` as the drawing contract; `OverlayOptions` sets placement.
- `IServiceScopeFactory` in the service constructors — one scope per dialog/window/overlay.

When the compiler reports a missing member, check `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` of the
package before inventing a name. If it is not there, it does not exist.
