# ADR 0001: History, cache and release order inside the navigation stack

- Status: accepted
- Date: 2026-11-25
- Scope: `Keel.Services.Navigation`

## Context

`NavigationService` is the public `INavigationService` implementation and the only navigation type an
application resolves. Over time it also became the owner of three unrelated things:

- the history of screens (an ordered list with the current screen last),
- the cache of screens kept by view model type,
- the shutdown path that empties both collections and decides in which order the screens are released.

A single lock guarded the two collections because a cache eviction from another thread must not split a
history change, and a navigation operation runs while the same collections are read. A change in any of the
three concerns meant editing the same class, and the class grew past the point where a reader could hold it.

## Decision

Split the storage and the release order into three internal types and keep `NavigationService` as the facade
that implements `INavigationService`:

| Type | Single responsibility |
| --- | --- |
| `NavigationStack` | The history: push, pop the current screen, remove anywhere, index, snapshot, clear. |
| `NavigationCache` | The screens kept by view model type: find, add, forget, detach all. |
| `NavigationRelease` | Which screens leave and in which order; completes when the release has run. |

`NavigationService` still creates screens, claims their ownership, runs the operations in order, marshals the
release to the owner thread, and exposes `INavigationService`, `Dispose` and `ShutdownAsync`.

The public surface does not change: `INavigationService` gains no member, `NavigationService` keeps its four
constructors and its public members, and the new types are `internal`.

### Boundaries

- `NavigationStack` and `NavigationCache` store `NavigationElement`s only. They do not pause, resume or
  destroy anything, do not know which screen is current (the cache never asks the history), and do not know
  about the dispatcher.
- `NavigationRelease` knows the release order and nothing about threading: it does not post, await or run
  hooks itself. Both collections are emptied under the shared gate in one step, so no navigation can observe
  a half-emptied stack during shutdown.
- `NavigationService` owns the shared `Lock`, the mutation queue (`SemaphoreSlim`) and the dispatcher. The
  stack and the cache lock the same `Lock`; it is reentrant, so a composite operation of the facade (for
  example "forget the cached screen and drop it from the history") holds it across several calls of both.

### Owner of the screens

`NavigationService` stays the owner: it creates the scope per screen, claims the instance through
`ScreenOwnership`, and links the nested stack to the screen that created it. `NavigationRelease` only receives
the action that detaches a nested stack from its owner (`NavigationElement.RemoveScope`) and runs it before
the first screen is released, so the owning screen cannot open another screen while its work area is torn
down. The root stack passes no action.

### Release order

1. Detach: history bottom to top, then the screens only the cache holds, in the order they were cached; a
   screen present in both collections is released once. Both collections are cleared before any hook runs.
2. On the owner thread: detach the stack from its owner screen, then release every screen with the existing
   `NavigationLifetime` order — pause, destroy (sync hook, then async hook), cancel the lifetime token,
   dispose the nested stacks, dispose the scope, release the ownership.
3. Complete the shutdown task after the last screen has been handed to the releaser.

A second release does nothing. This matters because a dispatcher may run the queued release after the
fallback has already run it inline.

### Why the queue and `ReleaseOnOwnerThread` stay in the facade

The queue answers "which operation moves the stack now" and the release marshalling answers "on which thread
may the screen be touched". Both are properties of an operation, not of the stored data: the history and the
cache are written only by the facade, and nesting a queue inside the storage would give every collection its
own ordering and let a cache eviction interleave with a navigation. Keeping them on the facade leaves exactly
one place that serializes operations of a stack, and it keeps the nested stack independent of the stack that
created it.

## Consequences

- A change in history storage touches `NavigationStack` only; a change in eviction touches `NavigationCache`
  only; a change in shutdown order touches `NavigationRelease` only.
- Behaviour is unchanged: public tests pass untouched, the nested stacks, the queue, the idempotent
  `Dispose`/`ShutdownAsync` and the owner-thread release keep their contracts.
- One regression is fixed on the way: a cached screen whose `OnCreatedAsync` throws now leaves the cache and
  is destroyed, instead of staying cached as a half-created instance with a live scope.
- The shared `Lock` is a coordination detail of the facade. If the components are ever reused outside a
  `NavigationService`, they need their own gate.

## Alternatives considered

- **One `NavigationStore` holding both collections.** Rejected: it would be the same god object with a new
  name, and the two collections still change for different reasons.
- **Separate locks per collection.** Rejected: composite operations (remove a cached screen from the cache
  and the history, empty both at shutdown) would need a lock order and could still be observed half-applied.
- **Moving the queue into `NavigationStack`.** Rejected: the queue serializes operations, not storage, and the
  operation also creates screens and runs hooks that the stack must not know about.
