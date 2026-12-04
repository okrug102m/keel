# Modules and view binding

**Use when** splitting an application into modules, using the generated `Add<Module>Module` entry point,
composing registrations, naming a view pair with a key, or opting into the `XViewModel -> XView` convention.

**Packages:** `Keel.Avalonia` (core plus the Avalonia layer). **README:** `#modules-and-view-binding`.

## Module

```csharp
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

- The generator writes `Keel.Generated.Orders.OrdersModuleExtensions.AddOrdersModule`; call that or
  `services.AddKeelModule<OrdersModule>()`. A second call is a no-op.
- The module class is parameterless. Services go through `builder.Services`: `Configure` runs before the
  provider exists.
- `DependsOn` is configured first. A missing dependency, a cycle, two modules with one name and a duplicate
  route across sources are startup errors (`KEEL070`–`KEEL075`).
- `Screen<T>`, `Fragment<T>`, `Dialog<T, TResult>`, `Overlay<T, TResult>` register a type. `Screen("key")`
  and `Fragment("key")` register a keyed pair. `Route` changes the last screen; `MapGroup("admin", …)` prefixes
  its screens, so `Screen<DashboardViewModel>("dashboard")` opens as `admin/dashboard`.
- The application may keep its own `Registration`: module tables and the application table are composed in
  reverse registration order; the application is asked first.

## Filters

```csharp
public sealed class RequireAdmin(ISession session) : IScreenFilter
{
    public Task InvokeAsync(ScreenContext context, ScreenNext next) =>
      session.IsAdmin ? next() : Task.CompletedTask;
}
```

- `UseFilter<T>()` after `Screen<T>()` applies to that screen; without a preceding typed screen it applies to
  the module.
  A group filter applies to every route under the prefix.
- The order is global, group, screen. A filter that does not call `next` keeps the current screen and the stack.

## View binding

```csharp
[View(typeof(BadgeView), Key = "badge")]
public sealed partial class BadgeViewModel : ViewModel;

services.Bind("badge", typeof(BadgeViewModel), typeof(BadgeView));
services.BindByName<HomeViewModel>();               // HomeViewModel -> HomeView
services.BindByName<HomeViewModel, HomeView>();     // explicit pair
```

```xml
<keel:KeyContent Key="badge" />
```

- Priority: `Bind` / `BindByName<T, TView>` > `[View]` > `BindByName<T>()` convention. A second binding without
  a replacement is an error.
- `KeyContent` is a passive slot: a filled slot wins, a declared pair is created in the screen scope, an unused
  slot stays empty without an error. It never creates a keyed `DataTemplate`.
- All tables are generated `switch` statements: no reflection, trimming and NativeAOT safe.

**Platforms:** everywhere. `KeyContent` needs the Avalonia layer; modules and binding live in the core.

**Sample:** `samples/AvaloniaApp/Modules/Orders/*`, `samples/AvaloniaApp/App.axaml.cs`.

**Traps:** taking module dependencies in the module constructor; calling `AddKeel(assemblies)` instead of the
generated entry point in a trimmed app; using a key as a route; expecting an unbound `KeyContent` to throw.

**Verify:** build the application and its module project; startup should fail on a missing `DependsOn` and a
duplicate route; a route smoke opens `admin/dashboard` and the keyed slot.
