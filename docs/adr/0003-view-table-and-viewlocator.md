# ADR 0003: A generated view table, and a temporary reflective ViewLocator

- Status: accepted
- Date: 2026-11-19
- Scope: view-model to view resolution (`ViewFactory`, `DataTemplatesBuilderExt`, `IViewTable`, `ViewLocator`)

## Context

A view model is turned into a view in two places: `ViewFactory.Create` for a screen created by navigation and
`DataTemplatesBuilderExt` for the implicit data templates of an application. The registration generator already
reads every `[View(typeof(SomeView))]` of the application, so the mapping is known when the application is
compiled. Reading it by reflection at run time would repeat work the compiler has done, add a scan of the
application assembly and make a trimmed or NativeAOT build depend on metadata that may have been removed.

`ViewLocator` is the old helper of that path. It reads `[View]` with `GetCustomAttribute`, falls back to the
`FooViewModel` -> `FooView` convention and calls `Assembly.GetType`. It is public and shipped, but the working
path no longer calls it.

## Decision

1. The registration generator writes `IViewTable` for the application. `ViewFactory` and
   `DataTemplatesBuilderExt` resolve a view through that table; an unknown model gets `FallbackView`. Neither
   type uses reflection.
2. `ViewLocator` stays in the shipped API for source and binary compatibility, is marked
   `[Obsolete("Use IViewTable; this reflective helper will be removed in v6.")]` and is removed in the next
   major version. Removing a public type in a minor version is not allowed.
3. The empty view table has one internal implementation: `NoViews`, used by the container and by
   `ViewFactory` when no generated table is registered. `ViewFactory.EmptyViewTable` was removed.
4. `UseDataTemplatesBuilderByAttributes` is the old name of `UseKeelDataTemplates`; it stays as an
   `[Obsolete]` alias until v6.
5. The object-typed `IOverlayService.AttachHost(object?)`/`DetachHost(object?)` and the one-argument
   `NavigationService(IServiceScopeFactory)` constructor are obsolete in 5.2.1. The typed host methods and
   the constructor that takes `IUiDispatcher` are the only application paths; the old members are removed
   in v6.
6. An architecture test in `tests/Keel.Avalonia.Tests/Architecture/ReflectionGuardTests.cs` fails when
   `System.Reflection`, `GetCustomAttribute`, `Assembly.GetType`, `Type.GetType` or
   `Activator.CreateInstance` appears in the desktop head outside three existing, documented places:
   `ConfigurableApplication` (the public `Assembly[]` of plugins), `ServiceCollectionExtensions` (the public
   `Assembly[]` overloads) and `EventHook` (the XAML event forwarder). A second test fails when any working
   source calls `ViewLocator`.

## Why the table is generated

- The mapping is static: an attribute on a view model names the view type. A generator can turn it into a
  `switch`/dictionary without a startup scan.
- The generated registration roots every view type with `DynamicDependency`, so trimming keeps the
  constructors `ViewFactory` uses.
- A missing pair is a compile-time concern, not a run-time lookup; an application without `[View]` still gets
  a deterministic fallback instead of a reflection failure.

## Why ViewLocator remains until v6

`ViewLocator` is in `PublicAPI.Shipped.txt`. Marking it obsolete is additive: existing applications compile,
with a warning that names the replacement. Deleting it now would be a breaking change in a minor release and
would break an application that called it directly, even though the framework no longer does.

## Consequences

- The normal view path is reflection-free and trim-safe.
- A caller of `ViewLocator` gets an obsolete warning today and a compile error in v6.
- The allowed-reflection list is explicit in the test. A new reflection use requires a deliberate edit of that
  list and a comment explaining why it is not on the view path.
- `README.md` and `README.ru.md` describe the generated table and the temporary status of `ViewLocator`
  instead of claiming that `[View]` never involves reflection.
