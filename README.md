# Keel

**English** · [Русский](README.ru.md)

A small MVVM framework for WPF and Avalonia: screens with a navigation stack, cached fragments, a
publish/subscribe messenger, change notification and commands.

One package dependency — `Microsoft.Extensions.DependencyInjection.Abstractions` — and nothing that
runs behind your back: no monitoring scope, no timers, no reflection over property getters. `[Observable]`
and `[RelayCommand]` are implemented by a source generator that ships inside the package and runs at
compile time, so there is nothing to enable at startup and nothing to pay for at runtime.

| Assembly | Target | Contents |
|---|---|---|
| `Keel` | `net10.0` | abstractions, `BindableBase`, view model bases, navigation, fragments, messenger, commands, the `[Observable]`/`[RelayCommand]` generator — **no WPF dependency** |
| `Keel.Wpf` | `net10.0-windows` | WPF `ConfigurableApplication`, `[View]` data templates, `TypeContent` and `KeyContent` |
| `Keel.Avalonia` | `net10.0` | the same for Avalonia 12 |

.NET 10 and C# 14: partial properties, `ArgumentNullException.ThrowIfNull` and friends, no conditional
compilation for older runtimes.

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

`OnStartup` builds an `IServiceProvider` from your `ConfigureServices` plus the framework services, and
scans the entry assembly for `IViewModel`, `IFragment` and `IWindowViewModel` implementations.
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

## View models

`ManagedObject` is the base of everything the framework creates: it holds the service scope the object
was resolved from (`Services`) and the lifecycle callbacks.

| Type | Purpose |
|---|---|
| `ViewModel` | a screen that lives on the navigation stack |
| `WindowViewModel` | the root model of a window, created once per application |
| `Fragment` | a reusable part of a screen, cached in that screen's scope |

`Services` is the scope of the screen: any dependency can be resolved from it, and it is disposed
together with the screen.

## Change notification

`BindableBase` raises `PropertyChanged` only from `SetProperty`, and only when the value really changed
(`EqualityComparer<T>.Default`). The property itself is one line — the generator writes the backing
field and the setter:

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

A notification happens exactly when a setter runs with a new value, on the thread that called the
setter. If you prefer to write it yourself, nothing breaks:

```csharp
private double progress;

public double Progress
{
    get => progress;
    set => SetProperty(ref progress, value);   // no event when the value is equal
}
```

A property computed from others is raised explicitly:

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
    private void Start() => Data.IsActive = true;

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private async Task RefreshAsync() => await api.LoadAsync();

    public bool CanRefresh => !IsBusy;
}
```

`Start()` becomes `StartCommand` (`RelayCommand`), `RefreshAsync()` becomes `RefreshCommand`
(`AsyncRelayCommand`). `CanExecute` accepts a `bool` property or a parameterless `bool` method, and is
re-evaluated whenever the view model raises `PropertyChanged` for it. A command is created on first
access, so a view model with ten commands allocates nothing until the UI asks for them.

Without the generator the same commands are written directly:

```csharp
public RelayCommand StartCommand { get; } = new(() => timer.Start(), () => !IsRunning);
public AsyncRelayCommand RefreshCommand { get; }
```

* `RelayCommand` / `RelayCommand<T>` — synchronous, `CanExecuteChanged` is raised only by
  `RaiseCanExecuteChanged()`.
* `AsyncRelayCommand` — starts the task and returns immediately; disables itself while running, so a
  second click cannot start a parallel run; reports failures through `ExecutionFailed`.

Misuse is a compile error, not a runtime surprise: a non-`partial` class, a property without a setter
or a method with parameters are reported as `KEEL001`…`KEEL012`.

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

Navigation is the screen's decision, not a fragment's. A part publishes an intent and the screen that
hosts it decides where to go, so the part stays independent of the screen it happens to sit in:

```csharp
// in a fragment
[RelayCommand]
private void Open() => messenger.Publish(new OrderOpened(orderId));

// in the screen that hosts it
messenger.Subscribe<OrderOpened>(e => navigation.NavigateTo<OrderViewModel>(saveHistory: true));
```

## Fragments

A fragment is a view model of a reusable part of a screen. It lives in the scope of the screen that
shows it and is identified in two ways.

**By type** — one instance per type per screen, created on first access:

```csharp
var chart = fragments.TypeFragment.GetOrCreate<ChartViewModel>();   // resolved once, OnCreated() on the first call
fragments.TypeFragment.Require<ChartViewModel>();                   // throws when it was never created
fragments.TypeFragment.TryGet<ChartViewModel>(out var existing);    // false instead of throwing
fragments.TypeFragment.Remove<ChartViewModel>();                    // destroys it, the next access creates a fresh one
```

```xml
<keel:TypeContent Data="{x:Type vm:ChartViewModel}" />
```

**By key** — a named slot that any code fills and replaces, so two places can show two instances of one
type with different data:

```csharp
fragments.KeyFragment.CreateFragment<ChartViewModel>("Left", pointsA);   // arguments go to the constructor
fragments.KeyFragment.CreateFragment<ChartViewModel>("Right", pointsB);
fragments.KeyFragment.SetFragment("Right", anotherInstance);            // replaces, the previous one is destroyed
fragments.KeyFragment.Require<ChartViewModel>("Left");                  // typed read
fragments.KeyFragment.RemoveFragment("Right");
```

```xml
<keel:KeyContent Key="Left" />
<ContentControl Content="{Binding Slots.Fragments[Right]}" />
```

Both lines do the same thing: `Fragments` is an observable dictionary, so a slot can be rendered by the
control, which keeps the key in the view, or by a plain binding, which needs the store on the view model.

| Need | Use |
|---|---|
| A part that exists once per screen (header, sidebar, the same summary in two places) | `TypeContent` → `GetOrCreate<T>()` |
| Several places with one type and different data | `KeyContent` + `CreateFragment<T>(key, …)` |
| A pre-built instance, or one received from elsewhere | `KeyContent` + `SetFragment(key, instance)` |
| N identical items, a feed, a list | not slots: `ItemsControl` + a collection |

`CreateFragment` resolves constructor dependencies from DI and passes the extra arguments to the
constructor, so a fragment that needs data (`new ChartViewModel(points)`) is still created by the
container.

One dependency, two paths: `IFragmentService` exposes `TypeFragment` and `KeyFragment`, and both are
served by the same scoped object, so a fragment created through one path is visible to the other. The
service also owns the instances — the only interface with `Dispose` (`IFragmentStore`) is never handed
to a view model.

The controls take the service from their own data context, which is inherited from the screen, so a
fragment belongs to the screen that shows it and dies with it. Replacing or emptying a slot raises
`INotifyCollectionChanged` (and `PropertyChanged` for `Item[]`), so both the control and the binding
above update immediately.

One instance lives in one place: putting the same object into the type cache and into a slot, or into
two slots, throws `InvalidOperationException` — otherwise `Dispose` would destroy it twice.

`IFragmentSlots.Fragments` is the keyed store — a read-only view of the same instance the methods
mutate; `IFragmentStore.Instances` is a flat collection of live fragments of both stores, in creation
order.

## Messaging

```csharp
messenger.Subscribe<OrderUpdated>(OnOrderUpdated);   // weak reference to `this`
messenger.Publish(new OrderUpdated(order));          // handlers on the calling thread
messenger.Unsubscribe<OrderUpdated>(OnOrderUpdated);
```

`Publish` snapshots the subscriber list (subscribing or unsubscribing inside a handler is safe), runs
every handler even if one throws and rethrows the collected exceptions as one `AggregateException`.
Subscriptions hold their target weakly — a forgotten unsubscribe does not leak, dead entries are pruned
on the next publish. Capturing lambdas are rejected with an `ArgumentException`, because such a
delegate would be collected immediately.

## Lifecycle

| Callback | `ViewModel` (screens) | `Fragment` (cached) |
|---|---|---|
| `OnCreated` | after `NavigateTo` resolved the screen | on the first `GetOrCreate`/`CreateFragment`/`SetFragment` |
| `OnPause` | when another screen is pushed on top | with its screen: the service pauses every live fragment |
| `OnResume` | when `Back()` returns to the screen | with its screen |
| `OnDestroy` | after the screen left the stack | on `Remove<T>()`/`RemoveFragment`, or scope disposal |

## Threading

Nothing in the framework polls or blocks. `SetProperty` raises on the calling thread; WPF and Avalonia
marshal scalar binding updates to the dispatcher by themselves, so a background loop can update a bound
property. `ObservableCollection` and other collections must still be changed on the UI thread.
Long-running work belongs in `AsyncRelayCommand` or an `async` method with `await Task.Delay` /
`await I/O` — never `Task.Wait()` or `Task.Delay(...).Wait()`, which block a thread pool thread.

## Dependency injection

`Microsoft.Extensions.DependencyInjection` is the composition root:

* `ConfigureServices(IServiceCollection)` — your registrations; they run before the provider is built.
* Framework services are added with `TryAdd…`, so your own implementations win.
* Lifetimes: `INavigationService` — singleton, `IFragmentService` (one instance behind
  `TypeFragment`, `KeyFragment` and `IFragmentStore`) and `IMessengerService` — scoped, one per screen
  scope, `IFragment` implementations — transient, `IViewModel` — scoped, `IWindowViewModel` —
  singleton.
* Fragments are registered through a factory, so a fragment with constructor arguments does not break
  the container validation; pass such arguments to `CreateFragment`.
* Assembly scanning is explicit: `AddKeel(typeof(App).Assembly)` or, by default, the entry assembly
  plus everything already loaded. Call `ForceLoadAssemblies()` before startup only if your view models
  live in an assembly that nothing touches yet.
* `AppContainer` is a plain `IServiceProvider`: `GetRequiredService<T>()`, `CreateScope()`, no
  container-specific API to learn.
* The provider is built with `ValidateOnBuild`, so a missing dependency fails at startup instead of at
  the first navigation.

## Samples

Two applications build the same screens on both stacks:

* `src/Example/WpfApp` — WPF: navigation, a screen with a typed fragment and two keyed slots;
* `src/Example/AvaloniaApp` — the same on Avalonia.

## Building and testing

```bash
dotnet build
dotnet test tests/Keel.Tests/Keel.Tests.csproj
```

```bash
dotnet test tests/Keel.Avalonia.Tests/Keel.Avalonia.Tests.csproj   # headless Avalonia, any OS
```

Core tests run on any OS. WPF projects build on Linux and macOS through `EnableWindowsTargeting`
(already enabled in `Directory.Build.props`); running the WPF and Avalonia samples needs a desktop
session.

## License

MIT — see [LICENSE](LICENSE).
