# ADR 0003: A generated view table (reflective ViewLocator removed)

- Status: accepted
- Date: 2026-11-19
- Scope: view-model to view resolution (`ViewFactory`, `DataTemplatesBuilderExt`, `IViewTable`)
- Supersedes: the temporary compatibility members of 5.2.x; they were removed in 5.3

## Context

A view model is turned into a view in two places: `ViewFactory.Create` for a screen created by navigation and
`DataTemplatesBuilderExt` for the implicit data templates of an application. The registration generator already
reads every `[View(typeof(SomeView))]` of the application, so the mapping is known when the application is
compiled. Reading it by reflection at run time would repeat work the compiler has done, add a scan of the
application assembly and make a trimmed or NativeAOT build depend on metadata that may have been removed.

`ViewLocator` was the old reflective helper of that path. The working path never called it, so it was removed
together with every other compatibility member instead of being carried into another major version.

## Decision

1. The registration generator writes `IViewTable` for the application. `ViewFactory` and
   `DataTemplatesBuilderExt` resolve a view through that table; an unknown model gets `FallbackView`. Neither
   type uses reflection.
2. `ViewLocator`, `UseDataTemplatesBuilderByAttributes`, the object-typed
   `IOverlayService.AttachHost`/`DetachHost`, the one-argument `NavigationService` constructor and the command
   name aliases are removed. There is no compatibility surface left.
3. The empty view table has one internal implementation: `NoViews`, used by the container and by
   `ViewFactory` when no generated table is registered.
4. An architecture test in `tests/Keel.Avalonia.Tests/Architecture/ReflectionGuardTests.cs` fails when
   `System.Reflection`, `GetCustomAttribute`, `Assembly.GetType`, `Type.GetType` or
   `Activator.CreateInstance` appears in the desktop head outside three existing, documented places:
   `ConfigurableApplication` (the public `Assembly[]` of plugins), `ServiceCollectionExtensions` (the public
   `Assembly[]` overloads) and `EventHook` (the XAML event forwarder). Further tests fail when a removed name
   or an `[Obsolete]` attribute appears in `src`.

## Why the table is generated

- The mapping is static: an attribute on a view model names the view type. A generator can turn it into a
  `switch`/dictionary without a startup scan.
- The generated registration roots every view type with `DynamicDependency`, so trimming keeps the
  constructors `ViewFactory` uses.
- A missing pair is a compile-time concern, not a run-time lookup; an application without `[View]` still gets
  a deterministic fallback instead of a reflection failure.

## Why ViewLocator was removed

The project explicitly chooses a clean API over backward compatibility: there is no `[Obsolete]` surface to
carry, and every application migrates to `IViewTable` and the typed host contracts. The architecture tests keep
the old names from returning unnoticed.

## Consequences

- The normal view path is reflection-free and trim-safe.
- A caller of `ViewLocator` gets a compile error and moves to the generated table.
- The allowed-reflection list is explicit in the test. A new reflection use requires a deliberate edit of that
  list and a comment explaining why it is not on the view path.
- `README.md` and `README.ru.md` describe the generated table and state that the reflective helper is gone.
