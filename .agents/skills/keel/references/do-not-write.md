# Do not write

Write against the generated API and the ports. These patterns either duplicate the framework or bypass a
contract.

## Anti-patterns

- `INotifyPropertyChanged` by hand on a screen, fragment, dialog or window (`BindableBase` does it).
- A navigation stack, a screen cache or a dialog callback on top of `INavigationService`/`IDialogService`.
- A busy flag and an error string next to `BusyState`.
- A disk cache next to `IMediaBlobStore`.
- Any direct `File.*` call for application data next to `IAppStorage`.
- `Preferences`, `NSUserDefaults`, `SecureStorage`, `ProtectedData`, `localStorage` or `crypto.subtle` called
  from a screen; use the port.
- A service locator (`container.GetService` inside a view model) where constructor injection is possible.
- A second registration of a view model or fragment "for safety"; the generated registration already covers it.
- Raising `PropertyChanged` or `CanExecuteChanged` by hand where a generated setter or `[DependsOn]` covers it.

## Prefer these APIs

- `ManagedObject.Messenger` — the scoped messenger without a constructor parameter.
- `[View]` + `UseKeelDataTemplates()` — the generated `IViewTable`; there is no name-based view lookup.
- `IOverlayHost` as the drawing contract; `OverlayOptions` sets placement.
- `IServiceScopeFactory` in the service constructors — one scope per dialog/window/overlay.

When the compiler reports a missing member, check `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` of the
package before inventing a name. If it is not there, it does not exist.
