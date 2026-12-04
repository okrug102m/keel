# Navigation and fragments

**Use when** replacing a hand-written screen stack, passing a parameter, returning a result, handling the back
button, keeping screens alive, guarding unsaved changes, or extracting a reusable part of a screen.

**README:** `#navigation`, `#fragments`.

## Stack

```csharp
NavigationService.NavigateTo<TitleViewModel>();                              // destroys everything below
_navigation.NavigateTo<FeaturesViewModel>("from Title", saveHistory: true);  // keeps it paused
_navigation.Back(Result);                                                   // result to OnNavigatedBack
await _navigation.NavigateToAsync<ReportViewModel>(id, saveHistory: true);  // waits for OnCreatedAsync
await _navigation.BackAsync(result);
_navigation.TryGoBack();          // false instead of InvalidOperationException
```

- `saveHistory` decides the fate of the screens **below**: `false` releases them at once, `true` pauses them.
  The clear happens after the new screen is created and before it enters the stack, so a failed creation keeps
  the old screen current.
- A shutdown whose dispatcher accepts the release but does not run it within five seconds frees the scopes
  without pause/destroy hooks and reports one `TimeoutException`; hooks never run on a foreign thread.
- Hooks: `OnNavigatedTo(parameter)` → `OnCreated`/`OnCreatedAsync` → `Navigated`; then `OnPause`/`OnPauseAsync` +
  `OnNavigatedFrom`; `OnResume`; `OnNavigatedBack(result)`; `OnDestroy`/`OnDestroyAsync`, then the lifetime token
  is cancelled and the scope disposed. A failure in steps 3–7 rolls the navigation back.
- The parameter and the result are `object?`: cast once in `OnNavigatedTo`/`OnNavigatedBack`.
- `CreateScope()` gives a nested stack with its own history, cache and screen scopes, tied to the parent screen:
  pause/resume/destroy propagate. Render it with `<keel:NavigationHost Service="{Binding Workspace}" />`.
- `NavigateToCached<T>()` keeps the instance (draft, scroll); the parameter applies on creation only; `Cached`,
  `RemoveCached<T>()`, `ClearCache()`. A cached screen is not destroyed by `Back()`.
- `INavigationGuard.CanLeaveAsync` is asked by `Back`, `NavigateTo` and `NavigateToCached` before anything changes;
  a refusal keeps the screen current.
- The system back chain (`views:BackRequestHandler` in the root): top overlay → nested stack → root stack → platform.

## Fragments

```csharp
[View(typeof(BadgeView))]
public class BadgeViewModel : Fragment
{
    public BadgeViewModel(string caption) => Caption = caption;   // data in, services from DI
}

_fragments.KeyFragment.CreateFragment<BadgeViewModel>("Left", "left");   // IFragmentSlots
_fragments.TypeFragment.GetOrCreate<SummaryViewModel>();                  // ITypedFragments
```

- Typed: one instance per type per screen (`TypeContent`). Keyed: named slots, same type several times
  (`KeyContent`), backed by an observable dictionary. A declared keyed pair is created on first attach; a slot
  filled by `CreateFragment`/`SetFragment` still wins.
- Fragments live in the screen scope: survive a re-render, pause/resume with the screen, die with it.
- `MasterDetail` + `TryGoBack` for master/detail; `TryGoBack` reports that the detail covers the master.

**Platforms:** everywhere. Windows are not involved; a nested stack works on a phone.

**Sample:** `samples/AvaloniaApp/ViewModels/NavigationViewModel.cs`, `NavigatorViewModel.cs`, `DetailViewModel.cs`,
`OrderTotalsFragment.cs`; views `NavigationView.axaml`, `NavigatorView.axaml`, `DetailView.axaml`.

**Traps:** assuming `NavigateTo` is async (it returns at the first suspension — await the async form when order
matters); treating `saveHistory` as "remember the previous screen"; putting a fragment in the container instead of
the screen scope; one cached instance used in two stacks (throws).

**Verify:** a test with `NavigationRecorder` for intent, or a headless test asserting the hook order and that the
scope is disposed after `Back`.
