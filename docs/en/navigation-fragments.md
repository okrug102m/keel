# Navigation and fragments

[English](navigation-fragments.md) · [Русский](../ru/navigation-fragments.md)

## Navigation stack

`INavigationService` keeps a stack of screens. Every screen is resolved from its own DI scope; the scope is
disposed with the screen, so scoped services and fragments live exactly as long as the screen.

```csharp
navigation.NavigateTo<HomeViewModel>();                    // replace the history
navigation.NavigateTo<DetailsViewModel>(saveHistory: true); // pause Home, keep it
navigation.Back();
```

```csharp
await navigation.NavigateToAsync<OrderViewModel>("42", saveHistory: true);
var result = await navigation.BackAsync(result: "saved");
```

The synchronous methods block on the asynchronous hooks. A screen that awaits UI work must be opened with
the asynchronous methods.

## Lifecycle

| Callback | When |
|---|---|
| `OnNavigatedTo(parameter)` | the screen becomes current, before `OnCreated` |
| `OnCreated` / `OnCreatedAsync` | after the screen is on the stack; the async part is awaited by `NavigateToAsync` |
| `OnPause` / `OnPauseAsync` | another screen is pushed on top |
| `OnResume` | `Back()` returns to the screen |
| `OnNavigatedBack(result)` | `Back(result)` closed the screen above |
| `OnDestroy` / `OnDestroyAsync` | the screen leaves the stack or the application shuts down |

`LifetimeToken` is cancelled after `OnDestroyAsync`, so background work started by the screen stops with it.
A failed `OnCreated`/`OnCreatedAsync` rolls the navigation back: the half-created screen and its scope are
destroyed, the previous screen is resumed, and the exception reaches the caller.

## Fragments

Fragments are reusable parts cached in the scope of the screen that shows them.

```csharp
public sealed class DetailsViewModel : ViewModel
{
    private readonly IFragmentService _fragments;

    public DetailsViewModel(IFragmentService fragments) => _fragments = fragments;

    public void Show()
    {
        _fragments.TypeFragment.GetOrCreate<ChartViewModel>();
        _fragments.KeyFragment.CreateFragment<BadgeViewModel>("Left", "left");
        _fragments.KeyFragment.CreateFragment<BadgeViewModel>("Right", "right");
    }
}
```

* **Typed** (`ITypedFragments`): one instance per type per screen.
* **Keyed** (`IFragmentSlots`): named slots; the same type can appear several times with different data.
  `Fragments` is an observable dictionary, so a replaced or removed slot updates a bound control.
* Constructor arguments go to `CreateFragment`; dependencies come from DI.
* Fragments are paused and resumed with their screen and destroyed when the screen scope is disposed.

## Rendering fragments in XAML

```xml
<keel:TypeContent Data="{x:Type vm:ChartViewModel}" />
<keel:KeyContent Key="Left" />
```

The control takes the fragment service from its `DataContext`, which is inherited from the screen. Two
keyed controls are two instances of one type; typed content is one instance for the whole screen.
