# ADR 0005: Module registration and table composition

- Status: accepted
- Date: 2026-12-03
- Scope: `Keel.Abstractions.Modules`, `Keel.Extensions.DependencyInjection`,
  `Keel.Services.Composition`, `Keel.Generators.Registration`, composition root

## Context

An application names one generated registration in `ConfigurableApplication.Registration`. The registration
writes a route table, a dialog table and a view table, and the container answers a lookup with the last
registration of each table. That is enough for a single assembly and it is why `AddKeel(registration)` and
`AddKeel(assemblies)` are so small.

A module breaks that assumption. Two modules and the application produce three registrations, three route
tables and three view tables. A last-wins table means that the module registered last answers every lookup,
and the routes, dialogs and views of the other modules disappear. A module also has no way to name its types
without making the application edit `Registration` or `PluginAssemblies`.

The composition root must therefore own two things it does not own today:

- a set of registrations instead of one;
- a merge of the tables that keeps the order of the modules and the existing single-registration behaviour.

The merge cannot use reflection: the framework promises a trim-safe path, and the generated tables are
`switch` statements precisely to avoid a startup scan. A module is a library, so it cannot depend on the
application type or on `ConfigurableApplication`; the only shared composition point is `IServiceCollection`.

## Decision

### The module contract

A module is a class that implements `IKeelModule`:

```csharp
public interface IKeelModule
{
    void Configure(IKeelModuleBuilder builder);
}
```

The class is parameterless. Dependencies are registered through `builder.Services`, never taken in the
constructor: `Configure` runs before the provider exists, so a constructor dependency would be a captive
dependency or an early container build.

A module is named once, on the class or on the assembly:

```csharp
[assembly: KeelModule("Orders", DependsOn = ["Core"])]

[KeelModule("Orders", DependsOn = ["Core"])]
public sealed class OrdersModule : IKeelModule
{
    public void Configure(IKeelModuleBuilder builder) => builder
        .Services.AddSingleton<IOrdersService, OrdersService>()
        .Screen<OrdersViewModel>()
        .Screen<OrderViewModel>()
        .Fragment<OrderTotalsFragment>();
}
```

The name is unique in the application. `DependsOn` names other modules; a missing dependency and a cycle are
startup errors, not silent order guesses.

### The builder

`IKeelModuleBuilder` has one property and the typed operations:

```csharp
public interface IKeelModuleBuilder
{
    IServiceCollection Services { get; }

    IKeelModuleBuilder Screen<TViewModel>() where TViewModel : class, IViewModel;
    IKeelModuleBuilder Fragment<TFragment>() where TFragment : class, IFragment;
    IKeelModuleBuilder Dialog<TDialog, TResult>() where TDialog : DialogViewModel<TResult>;
    IKeelModuleBuilder Overlay<TViewModel, TResult>() where TViewModel : DialogViewModel<TResult>;

    // The key is the key of a pair declared by [View(..., Key = "...")] or Bind("...", ...).
    IKeelModuleBuilder Screen(string key);
    IKeelModuleBuilder Fragment(string key);
}
```

- `Dialog` and `Overlay` are typed only. A dialog has a result type; a string key cannot name it, and the
  existing `IDialogTable` already covers text-based dialogs for callers that accept `object?`.
- `Screen(string key)` and `Fragment(string key)` are the only string-key operations. The key identifies a
  pair, not a route and not a module. A key that is missing or names a pair of the wrong role is a startup
  error; when the argument is a literal, the generator can report it at compile time.
- The route of `Screen("first")` defaults to `first`; `.Route("orders")` overrides it. A typed
  `Screen<T>()` keeps the route from `[Route]` or from the fluent call.

`AddKeelModule<TModule>() where TModule : IKeelModule, new()` registers one module. There is no
`AddKeelModule(string)`: a module is a compile-time type, and a string name would be a second lookup path
without a use case. The generated `Add<Module>Module(this IServiceCollection)` extension is the convenient
form and calls the same method.

### Composition

`KeelComposition` is a singleton instance stored in `IServiceCollection`. `AddKeel*` and the module
extensions add sources to it before the provider is built:

- registrations and their renderable types;
- `IViewTable`, `IKeyedViewTable`, `IRouteTable`, `IDialogTable` sources;
- module descriptors and their order.

The container registration of the tables depends on the number of sources:

- **One source:** the source is registered exactly as today. A generated table still wins over
  `NoViews`/`NoRoutes`/`NoDialogs` with the same last-registration rule, and an application table
  registered before `AddKeel` keeps its current behaviour.
- **More than one source:** a composite is registered. It asks the sources in **reverse registration
  order**, which is exactly today's last-wins rule. Modules are registered before the application
  registration, so the generated table of the application is asked first, then the module tables in
  reverse module order. A duplicate route between the application and a module is a startup error
  (`KEEL057`), not a priority decision.

The composite is only an implementation detail behind the existing `IViewTable`, `IRouteTable` and
`IDialogTable` interfaces. The interfaces do not change.

Generated tables are registered as instances (`KeelViews.Instance`) so the composition can hold them
without constructing them by reflection. A table registered by type from application code is captured
through its descriptor; the fallback for that uncommon path may use the type factory with a trimming
suppression, but the normal path never does.

### Order

Modules are sorted topologically by `DependsOn`. The order is deterministic and is the order of the
composite tables, the filter chain and the startup tasks. Diagnostics:

| Code | Meaning |
|---|---|
| `KEEL052` | module dependency cycle |
| `KEEL053` | dependency names an unknown module |
| `KEEL054` | two modules share a name |
| `KEEL055` | a type with `[KeelModule]` is not an `IKeelModule` |
| `KEEL056` | a module has a constructor with parameters |
| `KEEL057` | two sources declare the same route |

The module class must be parameterless; a constructor with parameters is `KEEL056` rather than a runtime
failure. `AddKeelModule` is idempotent: a second call for the same module does not duplicate screens or
services.

### Compatibility rules

- `IKeelRegistration`, `IViewTable`, `IRouteTable`, `IDialogTable` and their members do not change.
- `AddKeel(registration)` and `AddKeel(assemblies)` keep their signatures and return values.
- `ConfigurableApplication.Registration` and `PluginAssemblies` stay.
- An application without modules keeps the single-source path, including last-wins for an external table.
- `ConfigurableApplication.ViewModels` keeps its meaning; modules add types to the aggregated list instead
  of replacing it.
- New public members are additive and go to `PublicAPI.Unshipped.txt`.
- No `[Obsolete]`, no removed member, no renaming. The repository already has
  `Source_DoesNotContainObsoleteAttributes`, and it stays green.

### Old behaviour, new behaviour, opt-in

| Scenario | Before | After | What enables the new path |
|---|---|---|---|
| Application with `Registration` only | one table, last wins | exactly the same | nothing |
| Application with an external `IViewTable` | last wins | exactly the same | nothing |
| Application with `AddKeel(assemblies)` | scan | exactly the same | nothing |
| Application + one module | module tables clobber the application | composite in reverse registration order; the application table stays last | `AddKeelModule<T>()` / `Add<Module>Module()` |
| Application + two modules | one module answers, the other disappears | composite in reverse registration order | `AddKeelModule<T>()` for both |
| `ConfigurableApplication.ViewModels` | application types | application types plus module types | a module is registered |
| Route/dialog/view lookup | one table | one table until a module is added | a module is registered |

## Consequences

- A module is a plain class library that references `Keel`/`Keel.Avalonia`; it does not know the host,
  the lifetime or the platform head.
- The composition root can add a module in `ConfigureServices` and the application in `Registration`
  without either side knowing the other.
- The single-source path stays byte-for-byte the current behaviour; the composite path exists only when
  it is needed.
- The table interfaces stay stable, so a custom table and the existing tests keep working.
- A runtime module unload is not supported: .NET does not unload an assembly that is referenced statically.
  Module registration happens before `BuildServiceProvider`; a dynamic plugin loader is a separate feature.
- Nested containers are not part of the design: one root container, one scope per screen, as today.
- A configuration file that names routes or modules is not part of the design: it would remove the
  compile-time checks and the trim-safe path.
