# Keel

**English** · [Русский](README.ru.md)

A small MVVM framework for WPF and Avalonia: screen navigation with a stack, cached fragments (keyed
view models), a publish/subscribe messenger, change notification and commands.

No third-party libraries: the only package dependency is
`Microsoft.Extensions.DependencyInjection.Abstractions`, and there is no hidden monitoring, no
background timers and no reflection over property getters. `[Observable]` and `[RelayCommand]` are
implemented by a source generator that ships inside the package and runs at compile time, so there is
nothing to enable at startup and nothing to pay for at runtime.

| Assembly | Targets | Contents |
|---|---|---|
| `Keel` | `net462`, `net8.0`, `net10.0` | abstractions, `BindableBase`, view model bases, navigation, fragments, messenger, commands — **no WPF dependency** |
| `Keel.Wpf` | `net462`, `net10.0-windows` | WPF `ConfigurableApplication` and `[View]` data templates |
| `Keel.Avalonia` | `net8.0`, `net10.0` | the same for Avalonia (12.x) |

## Quick start

`App.xaml` — the application root is the `Keel.Wpf` assembly:

```xml
<keel:ConfigurableApplication x:Class="MyApp.App"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:keel="clr-namespace:Keel;assembly=Keel.Wpf" />
```

`App.xaml.cs`:

```csharp
public partial class App
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);                     // builds the service provider

        this.UseDataTemplatesBuilderByAttributes();

        var services = AppContainer!;
        MainWindow = services.GetRequiredService<MainWindow>();
        MainWindow.DataContext = services.GetRequiredService<ShellViewModel>();
        MainWindow.Show();
    }

    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton(_ => new MainWindow());
    }
}
```

`OnStartup` builds an `IServiceProvider` from your `ConfigureServices` plus the framework services,
and scans the entry assembly for `IViewModel`, `IFragment` and `IWindowViewModel` implementations.
`OnExit` disposes the provider, which destroys the screens left on the stack.

## Avalonia

The core, the DI setup, the notification model and the commands are shared; only the application root
and the templates differ.

```csharp
// App.axaml: <keel:ConfigurableApplication xmlns:keel="clr-namespace:Keel;assembly=Keel.Avalonia" ... />
public partial class App : Keel.ConfigurableApplication
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();   // builds the service provider

        this.UseDataTemplatesBuilderByAttributes();

        var window = new MainWindow
        {
            DataContext = AppContainer!.GetRequiredService<MainWindowViewModel>()
        };

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = window;
    }
}
```

`[View(typeof(TestView))]` becomes a `ViewDataTemplate` in `Application.DataTemplates`, so a
`ContentControl` bound to a screen renders its view without any extra markup. The provider is disposed
on `IControlledApplicationLifetime.Exit`, which destroys the screens left on the stack.

Full sample: `src/Example.Avalonia` (the WPF one is `src/Example`). Its headless tests in
`tests/Keel.Avalonia.Tests` run on Linux without a display.

## Change notification

`BindableBase` raises `PropertyChanged` only from `SetProperty`, and only when the value really
changed (`EqualityComparer<T>.Default`). The property itself is one line: the generator writes the
backing field and the setter.

```csharp
public partial class ProgressViewModel : ViewModel
{
    [Observable]
    public partial double Progress { get; set; }
}
```

What the compiler sees:

```csharp
private double progress = default!;

public partial double Progress
{
    get => progress;
    set => SetProperty(ref progress, value);
}
```

There is nothing to enable and nothing polling in the background: no `ApplicationMonitorScope`, no
15 ms timer, no reflection over getters. A notification happens exactly when a setter runs with a new
value, on the thread that called the setter.

Without the generator — C# 12 or older, where partial properties do not exist — write the property
explicitly:

```csharp
private double progress;

public double Progress
{
    get => progress;
    set => SetProperty(ref progress, value);   // no event when the value is equal
}
```

If a property is computed from other properties, raise it explicitly:

```csharp
public bool IsIdle => !IsRunning;

public bool IsRunning
{
    get => isRunning;
    set => SetProperty(ref isRunning, value, () => OnPropertyChanged(nameof(IsIdle)));
}
```

## Commands

The generator turns a parameterless method into a command:

```csharp
public partial class TestViewModel : Fragment
{
    [RelayCommand]
    private void Start() => Data.IsActiv = true;

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private async Task RefreshAsync() => await api.LoadAsync();

    public bool CanRefresh => !IsBusy;
}
```

`Start()` becomes `StartCommand` (`RelayCommand`), `RefreshAsync()` becomes `RefreshCommand`
(`AsyncRelayCommand`). `CanExecute` accepts a `bool` property or a parameterless `bool` method. A
command is created on first access, so a view model with ten commands allocates nothing until the UI
asks for them.

Without the generator the same commands are written directly:

```csharp
public RelayCommand StartCommand { get; }
public AsyncRelayCommand RefreshCommand { get; }

StartCommand = new RelayCommand(() => timer.Start(), () => !IsRunning);
RefreshCommand = new AsyncRelayCommand(RefreshAsync);
```

* `RelayCommand` / `RelayCommand<T>` — synchronous, `CanExecuteChanged` is raised only by
  `RaiseCanExecuteChanged()`.
* `AsyncRelayCommand` — starts the task and returns immediately; disables itself while running so a
  second click cannot start a parallel run; report failures through `ExecutionFailed`.

## Navigation

```csharp
navigation.NavigateTo<HomeViewModel>();                      // replaces the whole history
navigation.NavigateTo<DetailsViewModel>(saveHistory: true);  // keeps the current screen paused
navigation.CanGoBack;
navigation.Back();                                           // destroys the current screen, resumes the previous
```

`Back()` throws `InvalidOperationException` when there is nothing to go back to. Each screen is
resolved from its own service scope, which is disposed together with the screen, so scoped
dependencies (`IFragmentService`, `IMessengerService`, your own) live exactly as long as the screen.

## Fragments

Fragments are view models cached by key, for partial views that should survive navigation:

```csharp
var fragment = fragments.CreateFragment<ChartViewModel>("chart");  // stored, OnCreated() called
fragments.SetFragment("chart", existingFragment);                  // replaces, destroys the previous one
fragments.RemoveFragment("chart");                                 // destroys and removes the key
```

```xml
<ContentControl Content="{Binding FragmentService.Fragments[chart]}" />
```

`Fragments` is `IReadOnlyDictionary<string, IFragment>`. The underlying collection raises
`INotifyCollectionChanged`, so bindings work, but the cache is mutated only through the methods above.

## Messaging

```csharp
messenger.Subscribe<OrderUpdated>(OnOrderUpdated);   // weak reference to `this`
messenger.Publish(new OrderUpdated(order));          // handlers on the calling thread
messenger.Unsubscribe<OrderUpdated>(OnOrderUpdated);
```

`Publish` snapshots the subscriber list (subscribing or unsubscribing inside a handler is safe),
runs every handler even if one throws and rethrows the collected exceptions as one
`AggregateException`. Subscriptions hold their target weakly — a forgotten unsubscribe does not leak,
dead entries are pruned on the next publish. Capturing lambdas are rejected with an
`ArgumentException`, because such a delegate would be collected immediately.

## Lifecycle

| Callback | `ViewModel` (screens) | `Fragment` (cached) |
|---|---|---|
| `OnCreated` | after `NavigateTo` resolved the screen | after the fragment was stored under a key |
| `OnPause` | when another screen is pushed on top | — |
| `OnResume` | when `Back()` returns to the screen | — |
| `OnDestroy` | after the screen left the stack | on replace, `RemoveFragment`, or service disposal |

## Threading

Nothing in the framework polls or blocks. `SetProperty` raises on the calling thread; WPF and Avalonia
marshal scalar binding updates to the dispatcher by themselves, so a background loop can update a
bound property. `ObservableCollection` and other collections must still be changed on the UI thread.
Long-running work belongs in `AsyncRelayCommand` or an `async` method with `await Task.Delay` /
`await I/O` — never `Task.Wait()` or `Task.Delay(...).Wait()`, which block a thread pool thread.

## Dependency injection

`Microsoft.Extensions.DependencyInjection` is the composition root:

* `ConfigureServices(IServiceCollection)` — your registrations; they run before the provider is built.
* Framework services are added with `TryAdd…`, so your own implementations win.
* Lifetimes: `INavigationService` — singleton, `IFragmentService` / `IMessengerService` — scoped
  (one per screen scope), `IFragment` implementations — transient, `IViewModel` — scoped,
  `IWindowViewModel` — singleton.
* Assembly scanning is explicit: `AddKeel(typeof(App).Assembly)` or, by default, the entry
  assembly plus everything already loaded. Call `ForceLoadAssemblies()` before startup only if your
  view models live in an assembly that nothing touches yet.
* `AppContainer` is a plain `IServiceProvider`: `GetRequiredService<T>()`, `CreateScope()`, no
  container-specific API to learn.
* The provider is built with `ValidateOnBuild`, so a missing dependency fails at startup instead of
  at the first navigation.

## Migrating from 3.x

* The library was renamed from `FragmentManager` to `Keel`; the 3.x package stays on NuGet and is
  frozen. Namespaces, assemblies and package ids changed accordingly.
* `Keel.Wpf` (new package) holds the WPF layer; the core assembly is UI-agnostic.
  Update `assembly=` in `App.xaml`.
* `Autofac` → `Microsoft.Extensions.DependencyInjection`: `ConfigureContainer(ContainerBuilder)` became
  `ConfigureServices(IServiceCollection)`, `AppContainer.Resolve<T>()` became
  `AppContainer.GetRequiredService<T>()`, `ILifetimeScope` became `IServiceScopeFactory` /
  `IServiceProvider`.
* `Shuriken` is gone; `ObservableViewModel` / `ObservableFragment` → `ViewModel` / `Fragment` and
  `UseShuriken()` is removed.
* `[Observable]` stays, but now it is a compile-time generator instead of runtime weaving: the
  property must be declared `public partial T Name { get; set; }` and the class `partial`
  (C# 13+, `<LangVersion>latest</LangVersion>`). No attribute on the class, no polling, no reflection.
* `Shuriken.Command` / `AsyncCommand` → `[RelayCommand]` on a parameterless `void` or `Task` method;
  the property name is the method name without `Async` plus `Command`.
* The 15 ms property monitoring loop is gone as well: notifications are raised by the setters.
* `INavigationService.OnNavigated` → `Navigated`; added `CanGoBack`.
* `Back()` on the root screen throws `InvalidOperationException` (was `NullReferenceException`).
* `IFragmentService.RemoveFragment` removes the key (was: kept it with a `null` value and crashed on
  `Dispose`). `IFragmentService` calls `OnCreated()` for created and replaced fragments.
* `IMessengerService.Publish` is exception-isolated, thread-safe, and subscriptions are weak.
* `IFragmentService.Fragments` is `IReadOnlyDictionary<string, IFragment>`.
* `BindableBase.SetProperty(Action<T>, …)` overloads removed; `OnPropertyChanged` is protected.
* `ConfigurableApplication` builds the provider in `OnStartup`, `AppContainer` is nullable.
* Targets: `net462` and `net10.0` / `net10.0-windows`.

## Building and testing

```bash
dotnet build
dotnet test tests/Keel.Tests/Keel.Tests.csproj
```

```bash
dotnet test tests/Keel.Avalonia.Tests/Keel.Avalonia.Tests.csproj   # headless Avalonia, any OS
```

The core tests run on any OS. Building the WPF projects on Linux/macOS works with
`EnableWindowsTargeting` (already set in `Directory.Build.props`); running the WPF and Avalonia
samples requires a desktop session (Windows, Linux with X11/Wayland, or macOS).

## License

MIT — see [LICENSE](LICENSE).
