# Do not write — removed in 5.3.0

Every symbol below was public before 5.3.0 and is gone or renamed. Code written from memory or from an older
example will not compile. Replace, do not re-add.

## Removed public surface

| Removed | Replacement |
|---|---|
| `Keel.Services.Composition.ViewLocator` and `ViewLocator.Resolve` | `[View]` + `UseKeelDataTemplates()`; `IViewTable`/`ViewFactory` |
| `DataTemplatesBuilderExt.UseDataTemplatesBuilderByAttributes` | `this.UseKeelDataTemplates()` on `ConfigurableApplication` |
| `IOverlayService.AttachHost(object?)` / `DetachHost(object?)` | `OverlayService.Attach(IOverlayHost)` / `Detach(IOverlayHost)`; `IOverlayHost.Show/Hide/Update` |
| `OverlayHost.Show(Avalonia.Controls.Control, bool, bool, Action)` | `IOverlayHost.Show(object content, OverlayOptions options, Action close)`; use `OverlayHost` inside `ApplicationRoot` |
| `OverlayService(IServiceProvider, IViewFactory, IUiDispatcher)` | `OverlayService(IServiceScopeFactory, IViewFactory, IUiDispatcher)` — prefer DI |
| `WindowService(IServiceProvider, IViewFactory, IWindowPlacementStore, IUiDispatcher)` | `WindowService(IServiceScopeFactory, …)` — prefer DI |
| `DialogService(IServiceProvider, IDialogHost[, IDialogTable[, ITypeFactory]])` | `DialogService(IServiceScopeFactory, IDialogHost[, IDialogTable[, ITypeFactory]])` — prefer DI |
| `NavigationService(IServiceScopeFactory)` (single-argument form) | `NavigationService(IServiceScopeFactory, IRouteTable[, IUiDispatcher])` — prefer `INavigationService` from DI |
| `RelayCommand.RaiseCanExecuteChanged()` | `NotifyCanExecuteChanged()` (also on `RelayCommand<T>`, `AsyncRelayCommand`, `AsyncRelayCommand<T>`) |
| `AsyncRelayCommand.IsExecuting` | `IsRunning` (`IAsyncRelayCommand.IsRunning`) |
| `AsyncRelayCommand<T>.IsExecuting` | `IsRunning` |

## Do not reintroduce

- `INotifyPropertyChanged` by hand on a screen, fragment, dialog or window (`BindableBase` does it).
- A navigation stack, a screen cache or a dialog callback on top of `INavigationService`/`IDialogService`.
- A busy flag + error string pair next to `BusyState`.
- A disk cache next to `IMediaBlobStore`.
- Any direct `File.*` call for application data next to `IAppStorage`.
- `Preferences`, `NSUserDefaults`, `SecureStorage`, `ProtectedData`, `localStorage` or `crypto.subtle` called from a
  screen; use the port.
- A service locator (`container.GetService` inside a view model) where constructor injection is possible.
- A second registration of a view model or fragment "for safety"; the generated registration already covers it.

## 5.3.0 additions to use

- `ManagedObject.Messenger` — the scoped messenger without a constructor parameter.
- `IViewTable` / `ViewFactory` — the non-reflective replacement for `ViewLocator`.
- `IOverlayHost` as the drawing contract; `OverlayOptions` is the only way to set placement now.
- `IServiceScopeFactory` in the service constructors — one scope per dialog/window/overlay.

When the compiler reports a missing member, check `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt` of the
package before inventing a name. If it is not there, it does not exist in 5.3.0.
