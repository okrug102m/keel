# ADR 0006: Keyed view pairs, `KeyContent` and `BindByName`

- Status: accepted
- Date: 2026-12-03
- Scope: `Keel.Attributes.ViewAttribute`, `Keel.Abstractions.Views`,
  `Keel.Avalonia.Content.KeyContent`, `Keel.Generators.Registration`, `Keel.Extensions.Views`

## Context

Today a view model is bound to a view by a type: `[View(typeof(HomeView))]`. The registration generator writes
`IViewTable` as a comparison of types, and `ViewFactory` and `DataTemplatesBuilderExt` use that table. ADR 0003
records the consequence: there is no name-based convention and no reflection on the view path.

The view layer already has two controls for showing a part of a screen:

- `TypeContent` resolves a fragment by type through `ITypedFragments`;
- `KeyContent` resolves a fragment by a string key through `IFragmentSlots`.

`KeyContent` is a passive slot. Without a declared pair it does not create anything; code fills the slot
with `CreateFragment` or `SetFragment`, and the control shows what is stored. An empty slot is a valid
state: a `KeyContent` that is never filled is not an error. This is the behaviour the new feature must
preserve. A keyed pair is the opt-in exception: when the application declares one, the empty slot pulls
that pair in.

The missing piece is a pair that a view can address by a string key without code in the view model and
without turning the view into a keyed `DataTemplate`. A pair is still a view model and its view; the key is
only the name under which the pair is known to the view and to the fluent registration.

## Decision

### Declaring a keyed pair

A key is declared on the pair, next to the view:

```csharp
[View(typeof(FirstView), Key = "first")]
public sealed partial class FirstViewModel : ViewModel;
```

`ViewAttribute` keeps its existing constructor and `ViewType` property. `Key` is an optional named argument;
an attribute without a key keeps the current behaviour.

A pair can also be declared without an attribute:

```csharp
services.Bind("first", typeof(FirstViewModel), typeof(FirstView));
```

Both forms produce the same keyed table. A duplicate key is a build error (`KEEL064`); a key on a type that
is not a view model or a fragment is `KEEL065`.

### The keyed table

The registration generator writes `IKeyedViewTable` next to `IViewTable`:

```csharp
public interface IKeyedViewTable
{
    bool TryResolve(string key, out Type viewModelType, out Type viewType);
}
```

The implementation is a `switch` over string literals, exactly like `IRouteTable` and `IDialogTable`. The
generated `KeelRegistration` registers the generated `KeelKeyedViews` table. Trimming and NativeAOT see
every view type because the generated code names it with `typeof`.

### `KeyContent` stays a passive slot

`KeyContent` remains the only control that understands a key. It does not create a `ContentControl` template,
does not add a keyed `DataTemplate` to `Application.Resources`, and is not used through
`ContentControl.ContentTemplate`/`StaticResource`.

On attach, on a `DataContext` change, and on a `Key` change it does this, in order:

1. If `IFragmentSlots` already stores the key, show that fragment. This is today's behaviour and it wins.
2. Otherwise, if `IKeyedViewTable` knows the key, create the pair in the scope of the screen:
   - an `IFragment` is created through `IFragmentSlots.CreateFragment(key, type)`, so it gets the fragment
     lifetime, pause and resume, and the destruction of the screen;
   - an `IViewModel` is created by the scoped `KeyedViewStore`, which attaches the scope, runs
     `OnCreated`, caches the instance by key and runs `OnDestroy` when the screen scope is disposed.
3. Otherwise, leave `Content` empty. No exception, no log entry, no diagnostic: an unused `KeyContent` is a
   valid slot.

The pair is cached by key in the screen, so two `KeyContent` controls with the same key show one instance.
The screen closes, the pair is destroyed. A `Fragment` additionally pauses and resumes with the screen;
a view-model pair is destroyed by its scoped store.

`KeyContent` does not decide whether the pair is a screen or a fragment. It only renders the pair. The role
matters at registration and navigation, not at the slot.

### Fluent registration

`Screen(string key)` and `Fragment(string key)` are explicit references to a keyed pair. They are the only
places where a missing key is an error:

- `Screen("first")` / `Fragment("first")` with a literal key: the generator or an analyzer reports
  `KEEL063` at build time when the key is unknown and `KEEL066` when the pair has the wrong role;
- a non-literal key: the error is raised at startup with the list of known keys.

`Screen("first")` defaults its route to `first`; `.Route("orders")` overrides it. A typed `Screen<T>()` keeps
the route from `[Route]` or the fluent call.

`Dialog("key")` and `Overlay("key")` are not part of this decision: a dialog has a result type and a string
key cannot name it. They stay typed.

### `BindByName`

`BindByName` is a separate convenience for an application that follows the naming convention
`XViewModel -> XView`:

```csharp
services.BindByName<HomeViewModel>();          // HomeViewModel -> HomeView
services.BindByName<HomeViewModel, HomeView>(); // explicit pair
```

The generator writes `INameViewResolver` with a `switch` over the view model type and over the simple and
full name. A view is a class that derives from `Avalonia.Controls.Control`; the match is by simple name in
the same assembly, and the name must be unique. Diagnostics:

| Code | Meaning |
|---|---|
| `KEEL060` | a `BindByName<T>()` call has no matching view |
| `KEEL061` | the simple name matches more than one view |
| `KEEL062` | the matched type is not an Avalonia control |
| `KEEL063` | `Screen("key")`/`Fragment("key")` names an unknown key |
| `KEEL064` | two keyed pairs share a key |
| `KEEL065` | a key is put on a type that is not a view model or a fragment |
| `KEEL066` | a keyed pair is used with the wrong role |

Priority:

1. `BindByName<TViewModel, TView>()` or `Bind("key", ...)` — explicit;
2. `[View(typeof(...))]` — explicit type;
3. `BindByName<TViewModel>()` — the generated naming convention.

A second binding for the same view model without an explicit `Replace` is an error, not last-wins.

### Compatibility rules

- `[View(Type)]`, `IViewTable`, `ViewFactory` and `UseKeelDataTemplates` keep their current behaviour for an
  application without a key or a name convention.
- A `KeyContent` with a filled slot shows the slot, exactly as today.
- A `KeyContent` without a pair stays empty, exactly as today.
- A `KeyContent` with a key that is also declared as a pair is the only new behaviour, and it is opt-in:
  the application has to add `[View(Key = ...)]` or `Bind(...)`.
- No `ContentControl.ContentTemplate`, no `StaticResource`, no keyed `DataTemplate`.
- New public members are additive and go to `PublicAPI.Unshipped.txt`.
- No `[Obsolete]`, no removed member, no renaming.

### Old behaviour, new behaviour, opt-in

| Scenario | Before | After | What enables the new path |
|---|---|---|---|
| `[View(typeof(HomeView))]` | type pair in `IViewTable` | exactly the same | nothing |
| `KeyContent` with a filled slot | shows the slot | exactly the same | nothing |
| `KeyContent` with no slot and no pair | empty | empty, no error | nothing |
| `KeyContent` with no slot and a keyed pair | empty (no keyed pairs exist) | creates the pair in the screen scope | `[View(Key = "...")]` or `Bind(...)` |
| `BindByName<T>()` | does not exist | generated naming convention | the call itself |
| Keyed `ContentControl` template | does not exist | not supported | never |
| Application without keys or names | current view path | exactly the same | nothing |

## Consequences

- A view can place `<keel:KeyContent Key="first" />` and the pair appears without code in the view model.
- The key is compile-time checked when it is a literal and the pair is known; an unused slot is not an error.
- The view path stays reflection-free: `IKeyedViewTable` and `INameViewResolver` are generated `switch`
  statements.
- `KeyContent` remains the only key control; there is no second way to render a keyed pair.
- Two pairs cannot share a key; the error names both declarations.
- `BindByName` is a convenience, not a second registration system: it produces the same `IViewTable` entry
  as `[View]`.
