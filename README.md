# FragmentManager

A small MVVM framework for WPF: navigation with a screen stack, cached fragments (keyed view models),
a publish/subscribe messenger and attribute-driven View ↔ ViewModel binding.

Two assemblies:

| Assembly | Targets | Contents |
|---|---|---|
| `FragmentManager` | `net462`, `net10.0` | abstractions, view model bases, navigation, fragments, messenger — **no WPF dependency** |
| `FragmentManager.Wpf` | `net462`, `net10.0-windows` | `ConfigurableApplication`, container wiring, `[View]` data templates, Shuriken base classes |

## Quick start

`App.xaml` — the application root is the `FragmentManager.Wpf` assembly:

```xml
<fragmentManager:ConfigurableApplication x:Class="MyApp.App"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:fragmentManager="clr-namespace:FragmentManager;assembly=FragmentManager.Wpf" />
```

`App.xaml.cs` — register your services, then build the data templates:

```csharp
public partial class App
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);              // builds AppContainer, calls ConfigureContainer

        this.UseDataTemplatesBuilderByAttributes();

        MainWindow = AppContainer!.Resolve<MainWindow>();
        MainWindow.DataContext = AppContainer.Resolve<ShellViewModel>();
        MainWindow.Show();
    }

    protected override void ConfigureContainer(ContainerBuilder builder)
    {
        builder.Register(context => new MainWindow()).SingleInstance();
    }
}
```

The container is created on startup and disposed on exit. `ConfigureContainer` is called once,
before the container is built, so no virtual calls happen from the constructor.

A screen and a view:

```csharp
[View(typeof(HomeView))]
public class HomeViewModel : ViewModel
{
    public override void OnCreated()  { /* screen is visible */ }
    public override void OnPause()    { /* another screen is on top */ }
    public override void OnResume()   { /* came back from the stack */ }
    public override void OnDestroy()  { /* screen left for good */ }
}

public class ShellViewModel : WindowViewModel
{
    public ShellViewModel(INavigationService navigation) : base(navigation) { }
    public override void OnCreated() => NavigationService.NavigateTo<HomeViewModel>();
}
```

`<ContentControl Content="{Binding Current}" />` renders the current screen:
`[View]` maps the view model type to a `DataTemplate` automatically.

## Navigation

```csharp
navigation.NavigateTo<DetailsViewModel>();                 // replaces the history
navigation.NavigateTo<DetailsViewModel>(saveHistory: true); // keeps the current screen paused on the stack
navigation.CanGoBack;                                      // false on the root screen
navigation.Back();                                         // destroys the current screen, resumes the previous one
```

`Back()` throws `InvalidOperationException` when there is nothing to go back to (`CanGoBack == false`).
Each screen is resolved from its own lifetime scope, which is disposed together with the screen,
so disposable dependencies are released with it.

## Fragments

Fragments are view models cached by key, for example partial views that should survive navigation:

```csharp
var fragment = fragments.CreateFragment<ChartViewModel>("chart");  // stored and OnCreated() called
fragments.SetFragment("chart", existingFragment);                  // replaces, destroys the previous one
fragments.RemoveFragment("chart");                                 // destroys and removes the key
```

```xml
<ContentControl Content="{Binding FragmentService.Fragments[chart]}" />
```

`Fragments` is exposed as `IReadOnlyDictionary<string, IFragment>`: the value can be bound (the
underlying collection still raises `INotifyCollectionChanged`), but the cache is changed only through
`CreateFragment` / `SetFragment` / `RemoveFragment`, so `OnCreated`/`OnDestroy` cannot be bypassed.

## Messaging

```csharp
messenger.Subscribe<OrderUpdated>(OnOrderUpdated);
messenger.Publish(new OrderUpdated(order));
messenger.Unsubscribe<OrderUpdated>(OnOrderUpdated);
```

`Publish` snapshots the subscriber list, so subscribing or unsubscribing inside a handler is safe.
Every handler runs even if another one throws; collected exceptions are rethrown as one
`AggregateException` after delivery.

Subscriptions hold the target **weakly**: a view model that forgot to unsubscribe is still collected,
and dead subscriptions are pruned on the next publish. Because of that, subscribe with a method group:

```csharp
messenger.Subscribe<OrderUpdated>(OnOrderUpdated);        // weak reference to `this`
messenger.Subscribe<OrderUpdated>(updated => Handle(updated)); // ArgumentException: closure
```

A lambda that captures state lives only inside the `Subscribe` call, so it would be collected
immediately and silently stop receiving messages — the service rejects such handlers instead of
hiding the bug. Unsubscribing in `OnDestroy` is still recommended: it releases the entry right away
instead of waiting for the next publish.

## Lifecycle

| Callback | `ViewModel` (screens) | `Fragment` (cached) |
|---|---|---|
| `OnCreated` | after `NavigateTo` resolved the screen | after the fragment was stored under a key |
| `OnPause` | when another screen is pushed on top | — |
| `OnResume` | when `Back()` returns to the screen | — |
| `OnDestroy` | after the screen left the stack | on replace, `RemoveFragment`, or service disposal |

## Threading

All services are UI-thread oriented. `Publish` runs handlers on the calling thread and the
fragment cache is not synchronized, so publish and navigate from the UI thread (or marshal with
`Dispatcher`).

## Migrating from 3.x

* Assembly split: WPF types moved to `FragmentManager.Wpf`; the core (`Abstractions`, `Models`,
  `Services`, `ViewModels`, `Attributes`) stays in `FragmentManager`. Update `assembly=` in `App.xaml`.
* `INavigationService.OnNavigated` → `Navigated`; added `CanGoBack`.
* `Back()` on the root screen throws `InvalidOperationException` instead of `NullReferenceException`.
* `IFragmentService.RemoveFragment` removes the key (was: kept it with a `null` value and crashed
  on `Dispose`).
* `IFragmentService` calls `OnCreated()` when a fragment is created or replaced.
* `IMessengerService.Publish` is exception-isolated and thread-safe; subscriptions keep their target
  weakly, so `Subscribe` expects a method group and rejects capturing lambdas.
* `IFragmentService.Fragments` is `IReadOnlyDictionary<string, IFragment>` (was a mutable
  `ObservableDictionary`).
* `BindableBase.SetProperty(Action<T>, …)` overloads removed; `OnPropertyChanged` is protected.
* `IWindowViewModel.Current` is nullable; `IInternalManagedObject` is no longer redundantly repeated
  in the derived interfaces.
* `ConfigurableApplication` builds the container in `OnStartup` (not in the constructor) and
  `AppContainer` is nullable.
* Packages: `Shuriken` 1.3.2 → 2.0.0 (adds the .NET Core/WPF asset), `Autofac` 5.1.2 → 9.3.4;
  `packages.config`, `App.config` binding redirects and `NETFramework` reference assemblies are gone.
* Targets: `net462` and `net10.0` / `net10.0-windows` (was `net462` only).

## Building and testing

```bash
dotnet build
dotnet test tests/FragmentManager.Tests/FragmentManager.Tests.csproj
```

The core tests run on any OS. Building the WPF projects on Linux/macOS works with
`EnableWindowsTargeting` (already set in `Directory.Build.props`); running the WPF sample requires
Windows.

## License

MIT — see [LICENSE](LICENSE).
