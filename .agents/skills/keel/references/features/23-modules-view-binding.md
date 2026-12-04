# Modules and view binding

**Use when** splitting an application into modules, using the generated `Add<Name>Module` entry point,
composing registrations, guarding screen navigation with filters, naming a view pair with a key, or opting
into the `XViewModel -> XView` convention.

**Packages:** `Keel.Avalonia` (core plus the Avalonia layer). **README:** `#modules-and-view-binding`.

## Decide the composition shape

- Use a module when an assembly owns its screens, fragments, dialogs and services and the host should not
  enumerate them. A module is the boundary for a feature or a separately built assembly.
- Keep the application `Registration` for a small application with no module boundary. A module-based app may
  still keep its own `Registration`; the tables compose.
- Do not call `AddKeel(assemblies)` in an app that uses modules. The generated `Add<Name>Module` and
  `AddKeelModule<T>()` compose the module tables; the assembly-scan path does not.

## Module

```csharp
using Keel.Abstractions.Modules;
using Keel.Attributes;
using Microsoft.Extensions.DependencyInjection;

[assembly: KeelModule("Orders")]

[KeelModule("Orders", DependsOn = ["Core"])]
public sealed class OrdersModule : IKeelModule
{
    public void Configure(IKeelModuleBuilder builder) => builder
        .Services.AddSingleton<IOrdersService, OrdersService>()
        .Screen<OrdersViewModel>()
        .Screen<OrderViewModel>().Route("order")
        .Fragment<OrderTotalsFragment>()
        .MapGroup("admin", group => group
            .Screen<DashboardViewModel>("dashboard")
            .UseFilter<RequireAdmin>());
}
```

- The generator writes
  `Keel.Generated.Orders.OrdersModuleExtensions.AddOrdersModule(this IServiceCollection)`.
  Call it, or call `services.AddKeelModule<OrdersModule>()` when the namespace is inconvenient.
- A second add is a no-op. `DependsOn` is configured first; it only names modules declared in the same assembly.
- The module class is public and parameterless. `Configure` runs before the provider exists, so dependencies
  cannot be injected into the module constructor; use `builder.Services`.
- A missing dependency, a cycle, two modules with one name, a non-module type, a parameterized constructor and a
  duplicate route are startup errors (`KEEL070`–`KEEL075`).

## Builder

`IKeelModuleBuilder` is fluent: every member returns the same builder.

| Member | Effect |
|---|---|
| `Services` | the module's `IServiceCollection`; register services, options and ports here |
| `Screen<T>()` | scoped screen; add `Route(...)` for a route, or call it inside `MapGroup` to use the group prefix |
| `Screen("key")` | screen from the keyed pair `[View(..., Key = "key")]` or `Bind`; the default route is the key |
| `Fragment<T>()` | transient typed fragment |
| `Fragment("key")` | keyed fragment from a declared pair |
| `Dialog<T, TResult>()` | scoped dialog with a result |
| `Overlay<T, TResult>()` | scoped overlay with a result |
| `Route("route")` | changes the route of the last `Screen(...)`; it throws after a fragment/dialog/overlay |
| `MapGroup(prefix, configure)` | routes the group's screens under a prefix |
| `UseFilter<T>()` | a module-wide or screen filter, depending on the preceding call |

`Screen<T>()` and `Fragment<T>()` register the type. `Screen("key")` and `Fragment("key")` do not register a
new type: they refer to the pair declared with `[View(..., Key = "key")]` or `Bind("key", ...)`. A missing key
is a compile-time error (`KEEL063`) and using a fragment key where a screen is required is `KEEL066`.

## Groups and filters

```csharp
builder.MapGroup("admin", group => group
    .Screen<DashboardViewModel>()                 // route: admin
    .Screen<UsersViewModel>("users")              // route: admin/users
    .UseFilter<RequireAdmin>());
```

- `Screen<T>()` inside a group uses the group prefix as its route.
- `Screen<T>("relative")` joins the prefix and the relative route.
- `Route("relative")` overrides the last screen in the group.
- `group.UseFilter<T>()` runs for every route under the prefix.

```csharp
public sealed class RequireAdmin(ISession session) : IScreenFilter
{
    public Task InvokeAsync(ScreenContext context, ScreenNext next) =>
      session.IsAdmin ? next() : Task.CompletedTask;
}
```

- A filter runs on the UI thread before the screen is created.
- `ScreenContext` exposes `ViewModelType`, `Parameter`, `SaveHistory`, `Route` and `Services`.
- Not calling `next` keeps the current screen and the navigation stack unchanged.
- Order: global filters, then group filters, then the screen filter.
- `UseFilter<T>()` after `Screen<T>()` attaches to that screen. After `Screen("key")`, `Fragment(...)`,
  `Dialog(...)` or `Overlay(...)` the typed-screen state is cleared, so it becomes a module-wide filter. For one
  keyed screen, use a group filter or a typed screen; do not assume the keyed screen scopes it.

## View binding

```csharp
[View(typeof(BadgeView), Key = "badge")]
public sealed partial class BadgeViewModel : ViewModel;

services.Bind("badge", typeof(BadgeViewModel), typeof(BadgeView));
services.BindByName<HomeViewModel>();               // HomeViewModel -> HomeView
services.BindByName<HomeViewModel, HomeView>();     // explicit pair
services.BindByName("App.ViewModels.HomeViewModel"); // full or unique short name
```

```xml
<keel:KeyContent Key="badge" />
```

- Priority: explicit `Bind` / `BindByName<T, TView>` > `[View]` > the `BindByName<T>()` convention.
- `BindByName<T>()` needs a unique `XView` for `XViewModel` in the same assembly; otherwise use the explicit
  form. `BindByName("name")` resolves a full or unique short name from the generated name table and throws when the
  table is first resolved if the name is unknown.
- Binding the same view model twice without a replacement is an error.
- A key is only a view-model/view key, never a route or a module name.
- `KeyContent` is a passive slot: a slot filled by `CreateFragment`/`SetFragment` wins, a declared pair is
  created in the screen scope, and an unused slot stays empty without an error.
- `KeyContent` never becomes a `ContentControl` and never creates a keyed `DataTemplate`; it creates one
  view-model per screen scope for the same key.
- `Screen("key")` and `Fragment("key")` are explicit references: a missing key fails, unlike an unused
  `KeyContent` slot.

## Composition and generated tables

An application may keep its own `Registration` and add any number of modules. Route, dialog, view and
keyed-view tables are composed instead of overwriting each other: the application is asked first, then module
tables in reverse registration order. A route declared by two sources is a startup error (`KEEL075`).

The generated tables are also available through DI when an integration needs to inspect them:

- `IKeelModuleTable.Names` and `TryResolve(name, out moduleType)`;
- `IKeyedViewTable.Keys` and `TryResolve(key, out viewModelType, out viewType)`;
- `INameViewResolver.Names` and `TryResolve(name, ...)`;
- `IRouteTableNames.Routes`.

All tables are generated `switch` statements or dictionaries: no reflection, trimming and NativeAOT safe.

## Diagnostics

| ID | Meaning |
|---|---|
| `KEEL063` | `Screen("key")`/`Fragment("key")` names a key with no declared pair |
| `KEEL064` | two view models use the same key |
| `KEEL066` | the key names a pair of the wrong role (fragment used as a screen or the reverse) |
| `KEEL070` | module dependency cycle |
| `KEEL071` | module depends on an unknown module |
| `KEEL072` | two modules use the same name |
| `KEEL073` | `[KeelModule]` is on a type that does not implement `IKeelModule` |
| `KEEL074` | module has no public parameterless constructor |
| `KEEL075` | a route is declared by two sources (runtime startup error) |

## Verification

- Build the module assembly and the host application; a missing `DependsOn` or a duplicate route must fail at
  startup, not at the first navigation.
- Smoke the generated entry point: `services.AddOrdersModule()` twice must not duplicate registrations.
- Smoke a grouped route (`admin/dashboard`) and a keyed slot (`KeyContent`) if the module uses them.
- Run `scripts/check-version.sh` and `scripts/check-coverage.sh .` from the skill directory when the repository
  documentation changes.
- For a consumer app, run `scripts/keel-audit.sh <project-dir>` and treat its module/binding findings as tasks.

**Platforms:** everywhere. `KeyContent` needs the Avalonia layer; modules and binding live in the core.

**Sample:** `samples/AvaloniaApp/Modules/Orders/*`, `samples/AvaloniaApp/App.axaml.cs`.

**Traps:** taking module dependencies in the constructor; calling `AddKeel(assemblies)` instead of the generated
entry point in a module-based app; using a key as a route; expecting an unbound `KeyContent` to throw; assuming
`UseFilter` after `Screen("key")` scopes to that screen; binding the same view model twice.
