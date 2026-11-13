# Keel

**English** · [Русский](README.ru.md)

📚 [Documentation](http://192.168.31.136:3000/rustam/Keel/wiki/Home) · [Документация](http://192.168.31.136:3000/rustam/Keel/wiki/RU-index)

Keel is a small MVVM framework for WPF and Avalonia: screens with a navigation stack, fragments —
reusable parts cached inside the screen that shows them, a global event channel, change notification and
commands. It is meant for applications with many screens and many reusable parts, where dragging in Prism
or ReactiveUI is more framework than the job needs.

Each package depends only on `Microsoft.Extensions.DependencyInjection`, and nothing runs behind your back:
no monitoring scope, no timers, no reflection over property getters. `[Observable]` and `[Command]` come
from a source generator that ships inside the package and runs at compile time, so there is nothing to enable
at startup and nothing to pay for at runtime.

## Why it exists

MVVM works out of the box on both platforms, but every application writes identical plumbing by hand:
`INotifyPropertyChanged` in every model, a `DataTemplate` per view in `App.xaml`, `ICommand` wrappers,
`ContentControl` juggling to place a part inside a screen, manual service scopes, and event subscriptions
that keep dead view models alive. Keel deletes that plumbing and keeps the rest: you write view models and
views, and XAML composes them.

| Task | Plain WPF / Avalonia | Keel |
|---|---|---|
| Notify about a change | field, property and a `SetProperty` call — about 8 lines per property | `[Observable]` over a `partial` property |
| Map a view model to its view | a `DataTemplate` block in `App.xaml` for every view | `[View(typeof(HomeView))]` on the class |
| A command | an `ICommand` field, `CanExecute`, manual `RaiseCanExecuteChanged()` calls | `[Command]` on a method |
| A computed property | a raise for it in every setter that feeds it, and a manual raise for a nested object | `[DependsOn(nameof(Source))]` once, on the computed member; a source that implements `INotifyPropertyChanged` is followed too |
| State of an operation | `IsBusy` and `Error` written by hand in every async method | `BusyState.RunAsync`, with the error text from `KeelRuntime` and an `onError` handler instead of a `catch` for logging |
| A part inside a screen | `ContentControl`, a property, a template, manual replacement and notification | `<keel:KeyContent Key="Left" />` or `<keel:TypeContent … />` |
| Dependencies of a screen | `new` everywhere, a static locator, or a scope managed by hand | one DI scope per screen, dependencies injected |
| Disposing a screen | a hand-written `Dispose` chain, scoped services that outlive the screen | the scope dies with the screen, fragments included |
| Part to screen communication | a direct reference to the parent, or an event that leaks | global events with weak subscriptions |
| Back navigation and pause | a hand-written stack; timers keep running under a covered screen | a stack with `Back()`, `saveHistory`, and pause reaching every part |

Where the saving comes from, concretely: a property costs a field, a property with a `SetProperty` call
and a `PropertyChanged` raise — four to eight lines, or one line on Keel. A command costs a field with
`CanExecute` and the calls that re-evaluate it, or one attribute on a method. A view costs a
`DataTemplate` block in `App.xaml`, or one attribute on the class. The saving is per member, so it grows
with the number of screens, parts and commands in the application.

### A screen, side by side

```csharp
// without Keel
public sealed class HomeViewModel : INotifyPropertyChanged
{
    private int _count;
    public event PropertyChangedEventHandler? PropertyChanged;
    public int Count
    {
        get => _count;
        set
        {
            _count = value;
            PropertyChanged?.Invoke(this, new(nameof(Count)));
        }
    }
    public ICommand StartCommand { get; }
    public HomeViewModel() => StartCommand = new RelayCommand(() => Count++);
}
```
```xml
<!-- without Keel: one template per view, written by hand -->
<DataTemplate DataType="{x:Type vm:HomeViewModel}">
    <views:HomeView />
</DataTemplate>
```
```csharp
// with Keel
[View(typeof(HomeView))]
public partial class HomeViewModel : ViewModel
{
    [Observable]
    public partial int Count { get; set; }

    [Command]
    private void Start() => Count++;
}
```

What Keel is not: no modules or regions, no container of its own, no validation framework, no navigation
by URL, no hidden conventions. You register services, you write view models, you compose views in XAML.

## Packages

Two packages. There is no separate core package: the `Keel` assembly and its generator travel inside both.

| Package | Target | Contents |
|---|---|---|
| `Keel.Wpf` | `net10.0-windows` | the whole core — abstractions, `BindableBase`, view model bases, navigation, fragments, global events, commands — plus the `[Observable]`/`[Command]` generator, the WPF `ConfigurableApplication`, view model ↔ view binding, `TypeContent` and `KeyContent`, and the `[DependencyProperty]`/`[AttachedProperty]` generator |
| `Keel.Avalonia` | `net10.0` | the platform-neutral core with both generators, plus the Avalonia `ConfigurableApplication`, view model ↔ view binding, `TypeContent` and `KeyContent`, and the `[StyledProperty]`/`[DirectProperty]`/`[AttachedProperty]` generator |

The only package dependency is `Microsoft.Extensions.DependencyInjection`. `Keel.Avalonia` also depends on
`Avalonia`; the WPF package uses the `Microsoft.WindowsDesktop.App.WPF` framework reference.

### What comes from where

Both generators are placed in `analyzers/dotnet/cs`, so one `PackageReference` is enough for everything.

| Piece | Inside the package | Role |
|---|---|---|
| `ViewModel`, `Fragment`, `BindableBase`, `ValidatableBase`, commands, navigation, messenger | `lib/*/Keel.dll` | logic and state, no UI |
| `[Observable]`, `[Command]` | `analyzers/dotnet/cs/Keel.Generators.dll` | properties and commands at compile time |
| `ConfigurableApplication`, `TypeContent`, `KeyContent`, converters, behaviors, triggers | `lib/*/Keel.Wpf.dll` or `Keel.Avalonia.dll` | platform integration |
| `[DependencyProperty]` / `[StyledProperty]` and friends | `analyzers/dotnet/cs/Keel.Wpf.Generators.dll` or `Keel.Avalonia.Generators.dll` | control properties at compile time |

### View model and view

A screen is a pair: a **view model** with the logic and a **view** with the XAML. The link is declared on the
view model, and `[View]` points from it at the view.

```csharp
// HomeViewModel.cs — the view model names its view
[View(typeof(HomeView))]
public sealed partial class HomeViewModel : ViewModel
{
    [Observable]
    public partial int Count { get; set; }
}
```

```csharp
// HomeView.xaml.cs — the view is a control from the same application
public sealed partial class HomeView : UserControl
{
}
```

```xml
<!-- HomeView.xaml — the XAML of that control -->
<UserControl x:Class="MyApp.Views.HomeView"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
    <TextBlock Text="{Binding Count}" />
</UserControl>
```

So the pair is `HomeViewModel` → `HomeView`: the attribute lives on the view model, the view is an ordinary
control, and nothing is registered by hand. `UseKeelDataTemplates()` turns every such pair into a
`DataTemplate`, so binding `HomeViewModel` anywhere renders `HomeView`.

## WPF

### Application root

`App.xaml` — the root element comes from `Keel.Wpf`:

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
        base.OnStartup(e);                            // builds the service provider

        this.UseDataTemplatesBuilderByAttributes();   // [View] → DataTemplate

        var services = AppContainer!;
        var window = services.GetRequiredService<MainWindow>();
        window.DataContext = services.GetRequiredService<ShellViewModel>();
        MainWindow = window;
        window.Show();
    }

    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton(_ => new MainWindow());
    }
}
```

`base.OnStartup` builds an `IServiceProvider` from `ConfigureServices` plus the framework services, and
scans the entry assembly for `IViewModel`, `IFragment` and `IWindowViewModel` implementations. The provider
is available as `AppContainer`, the scanned types as `ViewModels`. `OnExit` disposes the provider, which
destroys the screens that are still on the navigation stack.

### Binding a view to its view model

```csharp
[View(typeof(HomeView))]
public sealed class HomeViewModel : ViewModel
{
}
```

`this.UseDataTemplatesBuilderByAttributes()` turns every such pair into a `DataTemplate` in
`Application.Resources`, so a content control renders the view of whatever view model it is bound to:

```xml
<ContentControl Content="{Binding Current}" />
```

### Composing a screen

Controls live in the `Keel` namespace of the `Keel.Wpf` assembly:

```xml
xmlns:keel="clr-namespace:Keel;assembly=Keel.Wpf"
```

A part that exists once per screen, and two parts of one type with different data:

```xml
<StackPanel>
    <keel:TypeContent Data="{x:Type vm:ChartViewModel}" />
    <keel:KeyContent Key="Left" />
    <keel:KeyContent Key="Right" />
</StackPanel>
```

Every content control takes the fragment service from its own data context, which is inherited from the
screen, so a fragment lives exactly as long as the screen that shows it. Replacing a keyed slot
re-renders the control immediately.

## Avalonia

### Application root

`App.axaml`:

```xml
<keel:ConfigurableApplication xmlns="https://github.com/avaloniaui"
                              xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                              xmlns:keel="clr-namespace:Keel;assembly=Keel.Avalonia"
                              x:Class="MyApp.App"
                              RequestedThemeVariant="Default">
    <Application.Styles>
        <FluentTheme />
    </Application.Styles>
</keel:ConfigurableApplication>
```

`App.axaml.cs`:

```csharp
public partial class App : Keel.ConfigurableApplication
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();    // builds the service provider

        this.UseDataTemplatesBuilderByAttributes();   // [View] → ViewDataTemplate

        var window = new MainWindow
        {
            DataContext = AppContainer!.GetRequiredService<MainWindowViewModel>()
        };

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = window;
        }
    }

    protected override void ConfigureServices(IServiceCollection services)
    {
    }
}
```

Call `base.OnFrameworkInitializationCompleted` first: it builds the `IServiceProvider` from
`ConfigureServices` plus the framework services, and scans the entry assembly for `IViewModel`,
`IFragment` and `IWindowViewModel` implementations. The provider is available as `AppContainer`, the
scanned types as `ViewModels`. It is disposed on `IControlledApplicationLifetime.Exit`, which destroys the
screens that are still on the navigation stack.

### Binding a view to its view model

```csharp
[View(typeof(HomeView))]
public sealed class HomeViewModel : ViewModel
{
}
```

`this.UseDataTemplatesBuilderByAttributes()` adds a `ViewDataTemplate` to `Application.DataTemplates` for
every such pair, so a content control renders the view of whatever view model it is bound to:

```xml
<ContentControl Content="{Binding Current}" />
```

### Composing a screen

Controls live in the `Keel` namespace of the `Keel.Avalonia` assembly:

```xml
xmlns:keel="clr-namespace:Keel;assembly=Keel.Avalonia"
```

A part that exists once per screen, and two parts of one type with different data:

```xml
<StackPanel>
    <keel:TypeContent Data="{x:Type vm:ChartViewModel}" />
    <keel:KeyContent Key="Left" />
    <keel:KeyContent Key="Right" />
</StackPanel>
```

Every content control takes the fragment service from its own data context, which is inherited from the
screen, so a fragment lives exactly as long as the screen that shows it. Replacing a keyed slot
re-renders the control immediately.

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
(`EqualityComparer<T>.Default`). The property itself is one line — the generator writes the backing field
and the setter:

```csharp
public partial class ProgressViewModel : ViewModel
{
    [Observable]
    public partial double Progress { get; set; }
}
```

What the compiler sees:

```csharp
private double _progress = default!;

public partial double Progress
{
    get => _progress;
    set => SetProperty(ref _progress, value);
}
```

A notification happens exactly when a setter runs with a new value, on the thread that called the setter.
If you prefer to write it yourself, nothing breaks:

```csharp
private double _progress;

public double Progress
{
    get => _progress;
    set => SetProperty(ref _progress, value);   // no event when the value is equal
}
```

A property computed from others gets an explicit notification:

```csharp
private bool _isRunning;

public bool IsIdle => !IsRunning;

public bool IsRunning
{
    get => _isRunning;
    set => SetProperty(ref _isRunning, value, () => OnPropertyChanged(nameof(IsIdle)));
}
```

Lists bound to the UI keep their own notifications: use `ObservableCollection<T>` and change it on the
thread the UI runs on. The framework does not wrap collections and does not replace them.

## Commands

The generator turns a parameterless method into a command:

```csharp
public partial class TestViewModel : Fragment
{
    [Command]
    private void Start() => Data.IsActive = true;

    [Command(CanExecute = nameof(CanRefresh))]
    private async Task RefreshAsync() => await api.LoadAsync();

    public bool CanRefresh => !IsBusy;
}
```

`Start()` becomes `StartCommand` (`RelayCommand`), `RefreshAsync()` becomes `RefreshCommand`
(`AsyncRelayCommand`). `CanExecute` accepts a `bool` property or a parameterless `bool` method, and is
re-evaluated whenever the view model raises `PropertyChanged` for it. A command is created on first
access, so a view model with ten commands allocates nothing until the UI asks for them.

Without the generator a command is a field:

```csharp
public RelayCommand StartCommand { get; } = new(() => timer.Start(), () => !IsRunning);
public AsyncRelayCommand RefreshCommand { get; }
```

* `RelayCommand` / `RelayCommand<T>` — synchronous, `CanExecuteChanged` is raised only by
  `RaiseCanExecuteChanged()`.
* `AsyncRelayCommand` — starts the task and returns immediately; disables itself while running, so a
  second click cannot start a parallel run; reports failures through `ExecutionFailed`.

Misuse is a compile error, not a runtime surprise: a non-`partial` class, a property without a setter or
a method with parameters are reported as `KEEL001`…`KEEL012`.

## Navigation

```csharp
navigation.NavigateTo<HomeViewModel>();                       // replaces the whole history
navigation.NavigateTo<DetailsViewModel>(saveHistory: true);  // keeps the current screen paused
navigation.CanGoBack;
navigation.Back();                                           // destroys the current screen, resumes the previous
```

`Back()` throws `InvalidOperationException` when there is nothing to go back to. Each screen is resolved
from its own service scope, which is disposed together with the screen, so scoped dependencies
(`IFragmentService`, `IMessengerService`, your own) live exactly as long as the screen. Fragments of a
covered screen are paused with it and resumed when it comes back.

### A shell with its own stack

`CreateScope()` returns an independent stack over the same container: its own history, its own screen
scopes and its own cache. The root stack is untouched, which is what a shell with a permanent rail and a
work area needs — and `NavigationHost` draws it:

```csharp
public partial class ShellViewModel : ViewModel
{
    // Created in OnCreated: only then is this screen on the stack, and the nested stack is tied to it.
    public INavigationService? Workspace { get; private set; }

    public override void OnCreated()
    {
        Workspace = navigation.CreateScope();
        Workspace.NavigateToCached<ChatsViewModel>();
    }

    [Command] private void OpenContacts() => Workspace!.NavigateToCached<ContactsViewModel>();
    [Command] private void OpenSettings() => Workspace!.NavigateToCached<SettingsViewModel>();
}
```

```xml
<Grid ColumnDefinitions="80,360,*">
    <!-- the rail and the list stay here, in the shell -->
    <keel:NavigationHost Grid.Column="2" Service="{Binding Workspace}" />
</Grid>
```

The nested stack follows the screen that created it: pausing the shell pauses the current screen of the work
area and its fragments, resuming resumes it, destroying the shell disposes the whole nested stack together
with the cache. `CanGoBack` and `Back()` work inside their own stack.

### Cached sections

`NavigateToCached<T>` keeps the instance: the next call to the same type returns the same screen with its
draft and its scroll, without `OnCreated` — only `OnPause` of the screen that leaves and `OnResume` of the one
that returns. A switch A→B→A therefore costs nothing:

```csharp
workspace.NavigateToCached<ChatsViewModel>();   // created once
workspace.NavigateToCached<SettingsViewModel>();
workspace.NavigateToCached<ChatsViewModel>();    // same instance, state alive

workspace.Cached;                                // screens held by the cache
workspace.RemoveCached<SettingsViewModel>();     // OnDestroy + its scope is released
workspace.ClearCache();
```

`Back()` from a normal screen returns to the cached one and resumes it; a cached screen is never destroyed by
`Back()` or by a navigation that drops the history. The cache key is the screen type, so two screens of one
type with different data are fragments (`KeyFragment`), not cached screens. The parameter is passed only
when the screen is created; `saveHistory` does not apply.

### One chain for the system back gesture

A phone has a back button and a back gesture; a desktop mouse has a back button and a keyboard has
`BrowserBack`. All of them walk the same chain through `IBackRouter`: the top overlay first, then the nested
stack of the current screen, then the root one. Put one `BackRequestHandler` into the root of the window or
of the single view — it draws nothing and takes no space:

```xml
<!-- Avalonia: the platform raises BackRequested; WPF routes the mouse back button and the key -->
<views:BackRequestHandler />
```

When nothing is left to close the platform does what it would have done without Keel — closes the single view
or returns to the previous activity. `INavigationService.TryGoBack()` is the same step without the exception:
open a nested stack first when the back button of a work area must not close the whole shell.

Navigation is the screen's decision, not a fragment's. A part raises a global event and the screen that
hosts it decides where to go, so the part stays independent of the screen it happens to sit in:

```csharp
// in a fragment: it reports what the user did and nothing else
[Command]
private void Open() => events.Publish(new OrderOpened(orderId));

// in the screen that hosts it: the decision where to go lives here
events.Subscribe<OrderOpened>(e => navigation.NavigateTo<OrderViewModel>(saveHistory: true));
```

## Fragments

A fragment is a view model of a reusable part of a screen. It lives in the scope of the screen that shows
it and is identified in two ways.

**By type** — one instance per type per screen, created on first access:

```csharp
var chart = fragments.TypeFragment.GetOrCreate<ChartViewModel>();   // resolved once, OnCreated() on the first call
fragments.TypeFragment.Require<ChartViewModel>();                   // throws when it was never created
fragments.TypeFragment.TryGet<ChartViewModel>(out var existing);    // false instead of throwing
fragments.TypeFragment.Remove<ChartViewModel>();                    // destroys it, the next access creates a fresh one
```

In WPF the part is placed by the control, with the namespace of the `Keel.Wpf` assembly:

```xml
<UserControl xmlns:keel="clr-namespace:Keel;assembly=Keel.Wpf">
    <keel:TypeContent Data="{x:Type vm:ChartViewModel}" />
</UserControl>
```

In Avalonia the part is placed by the control, with the namespace of the `Keel.Avalonia` assembly:

```xml
<UserControl xmlns:keel="clr-namespace:Keel;assembly=Keel.Avalonia">
    <keel:TypeContent Data="{x:Type vm:ChartViewModel}" />
</UserControl>
```

**By key** — a named slot that any code fills and replaces, so two places can show two instances of one
type with different data:

```csharp
fragments.KeyFragment.CreateFragment<ChartViewModel>("Left", pointsA);   // arguments go to the constructor
fragments.KeyFragment.CreateFragment<ChartViewModel>("Right", pointsB);
fragments.KeyFragment.SetFragment("Right", anotherInstance);           // replaces, the previous one is destroyed
fragments.KeyFragment.Require<ChartViewModel>("Left");                 // typed read
fragments.KeyFragment.RemoveFragment("Right");
```

The keyed slots in WPF markup:

```xml
<UserControl xmlns:keel="clr-namespace:Keel;assembly=Keel.Wpf">
    <keel:KeyContent Key="Left" />
    <keel:KeyContent Key="Right" />
</UserControl>
```

The keyed slots in Avalonia markup:

```xml
<UserControl xmlns:keel="clr-namespace:Keel;assembly=Keel.Avalonia">
    <keel:KeyContent Key="Left" />
    <keel:KeyContent Key="Right" />
</UserControl>
```

| Need | Use |
|---|---|
| A part that exists once per screen (header, sidebar, a summary shown in two places) | `TypeContent` → `GetOrCreate<T>()` |
| Several places with one type and different data | `KeyContent` + `CreateFragment<T>(key, …)` |
| A pre-built instance, or one received from elsewhere | `KeyContent` + `SetFragment(key, instance)` |
| N identical items, a feed, a list | not slots: `ItemsControl` + a collection |

`CreateFragment` resolves constructor dependencies from DI and passes the extra arguments to the
constructor, so a fragment that needs data (`new ChartViewModel(points)`) is still created by the
container.

One dependency, two paths: `IFragmentService` exposes `TypeFragment` and `KeyFragment`, and both are
served by the same scoped object, so a fragment created through one path is visible to the other. The
service also owns the instances — the only interface with `Dispose` (`IFragmentStore`) is never handed to
a view model.

The controls take the service from their own data context, which is inherited from the screen, so a
fragment belongs to the screen that shows it and dies with it. Replacing or emptying a slot raises
`INotifyCollectionChanged` (and `PropertyChanged` for `Item[]`), so a control shows the new content at
once.

One instance lives in one place: putting the same object into the type cache and into a slot, or into two
slots, throws `InvalidOperationException` — otherwise `Dispose` would destroy it twice.

`IFragmentSlots.Fragments` is the keyed store — a read-only view of the same instance the methods mutate;
`IFragmentStore.Instances` is a flat collection of live fragments of both stores, in creation order.

### Why parts instead of plain properties

A part rendered by `TypeContent` or `KeyContent` is created by the container, so it gets constructor
dependencies and lives in the screen scope. A property would have to be filled by the screen itself,
which means the screen decides how to build every part and when to destroy it — that is the plumbing the
controls remove. When a part needs data at creation time, the screen passes it to `CreateFragment` and the
container still builds the instance.

## Global events

Every view model and fragment of a screen shares one event channel, `IMessengerService`:

```csharp
events.Subscribe<OrderUpdated>(OnOrderUpdated);   // weak reference to `this`
events.Publish(new OrderUpdated(order));          // handlers on the calling thread
events.Unsubscribe<OrderUpdated>(OnOrderUpdated);
```

A message is a plain class or record; the type is the topic. `Publish` snapshots the subscriber list
(subscribing or unsubscribing inside a handler is safe), runs every handler even if one throws, and
rethrows the collected exceptions as one `AggregateException`. Subscriptions hold their target weakly — a
forgotten `Unsubscribe` does not leak, dead entries are pruned on the next publish. Capturing lambdas are
rejected with an `ArgumentException`, because such a delegate would be collected immediately.

The channel is created with the screen scope, so a screen and all its parts see the same events, and the
channel dies with the screen.

## Lifecycle

| Callback | `ViewModel` (screens) | `Fragment` (cached) |
|---|---|---|
| `OnCreated` | after `NavigateTo` resolved the screen | on the first `GetOrCreate`/`CreateFragment`/`SetFragment` |
| `OnPause` | when another screen is pushed on top | with its screen: the service pauses every live fragment |
| `OnResume` | when `Back()` returns to the screen | with its screen |
| `OnDestroy` | after the screen left the stack | on `Remove<T>()`/`RemoveFragment`, or scope disposal |

## Threading

Nothing in the framework polls or blocks. `SetProperty` raises on the calling thread. WPF marshals scalar
binding updates to its dispatcher, but Avalonia does not guarantee that, and collections must be changed on
the UI thread. Keep the UI context in a background loop or marshal through `IUiDispatcher`.
Long-running work belongs in `AsyncRelayCommand` or an `async` method with `await Task.Delay` / `await`
I/O — never `Task.Wait()` or `Task.Delay(...).Wait()`, which block a thread pool thread.

## Dependency injection

`Microsoft.Extensions.DependencyInjection` is the composition root:

* `ConfigureServices(IServiceCollection)` — your registrations; they run before the provider is built.
* Framework services are added with `TryAdd…`, so your own implementations win.
* Lifetimes: `INavigationService` — singleton; `IFragmentService` (one instance behind `TypeFragment`,
  `KeyFragment` and `IFragmentStore`) and `IMessengerService` (the global event channel) — scoped, one per
  screen scope; `IFragment` implementations — transient; `IViewModel` — scoped; `IWindowViewModel` —
  singleton.
* Fragments are registered through a factory, so a fragment with constructor arguments does not break the
  container validation; pass such arguments to `CreateFragment`.
* The screens come from the registration the generator writes at compile time — no reflection, so trimming
  and NativeAOT see every view model:

  ```csharp
  public partial class App : Keel.ConfigurableApplication
  {
      protected override IKeelRegistration? Registration => Keel.Generated.KeelRegistration.Instance;

      protected override Assembly[] PluginAssemblies => [typeof(FeatureModule).Assembly];  // scanned too
  }
  ```

  Without the override the application keeps the assembly scan below; `ConfigureKeel(options => …)` applies
  the runtime settings and registers nothing.
* Assembly scanning stays for plugins the compiler cannot see: `AddKeel(typeof(App).Assembly)`, or by default
  the entry assembly plus the loaded assemblies that reference Keel. Call `ForceLoadAssemblies()` before
  startup only if your view models live in an assembly that nothing touches yet.
* `AppContainer` is a plain `IServiceProvider`: `GetRequiredService<T>()`, `CreateScope()`, no
  container-specific API to learn.
* The provider is built with `ValidateOnBuild`, so a missing dependency fails at startup instead of at the
  first navigation.

## Samples

* `src/Example/WpfApp` — a WPF application: a shell window, one screen that hosts one typed fragment and
  two keyed slots, commands on a fragment, and a feature gallery with every behavior, trigger, converter,
  dialog, window, navigation result and messenger path. Run it with `WpfApp.exe --smoke` to open the gallery
  directly.
* `src/Example/AvaloniaApp` — the Avalonia gallery: title screen, feature gallery, `AvaloniaApp --smoke` opens it directly.

The gallery is the executable version of the [feature matrix](http://192.168.31.136:3000/rustam/Keel/wiki/EN-feature-matrix).

## Infrastructure

The pieces every application writes by hand, with the same rules as the rest of Keel: no hidden threads, no
timers that poll, and an explicit way out of every state.

| Type | Problem it solves |
|---|---|
| `ObservableRangeCollection<T>` | `AddRange`, `ReplaceAll`, `ApplySort`, `RemoveAll` — one `Reset` per call instead of one event per item |
| `Debouncer` | a search box: one run after the user stops typing |
| `Throttler` | a refresh button: at most one run per interval |
| `IUiDispatcher` | one seam for the UI thread; WPF and Avalonia register their own, tests get `ImmediateUiDispatcher` |
| `BusyState` | `IsBusy`, `Error`, `Exception`, `RunAsync` and an optional `onError` handler, so a view binds to the state of an operation and a log line needs no `catch`; the text of `Error` comes from a formatter |
| `KeelRuntime` | `ErrorText` and `UnhandledError`: the text the user sees and the one receiver of background failures |
| `FireAndForget` | `Task` and `Task<T>` started without awaiting, with the exception observed instead of lost |
| `IDialogService` + `DialogViewModel<TResult>` | a dialog returns a typed result as a task, the caller awaits it; `Keel.Wpf`/`Keel.Avalonia` ship an `IDialogHost` that shows the view model in a window and closes it when the result is set |
| `DisposableBag` | one place to release every subscription of a screen |
| `ValidatableBase` | `INotifyDataErrorInfo` over `[Required]`, `[Range]`, `[StringLength]`: the generated setter validates on every assignment |
| `IMessengerService` | `IDisposable` subscriptions, weak or strong, filters, async handlers, request/response, per-subscription error policy and optional dispatch to the UI thread |

```csharp
public BusyState Loading { get; } = new();

private readonly DisposableBag _subscriptions = new();

public override void OnCreated() => _subscriptions.Add(Messenger.Subscribe<Saved>(OnSaved));

[Command]
private Task RefreshAsync() => Loading.RunAsync(LoadAsync);
```

## Navigation with parameters and results

A screen receives what it was opened with and answers the screen below it when it closes, so no shared
state and no static fields are needed to pass data between screens.

```csharp
public partial class OrderScreen : ViewModel, INavigationAware
{
    // Written by OnNavigatedTo before OnCreated, so the first load already knows the id.
    public string? OrderId { get; private set; }

    // The value NavigateToAsync was called with; cast it once, here, and keep a typed property.
    public void OnNavigatedTo(object? parameter) => OrderId = (string?)parameter;

    // What the screen closed on top of this one passed to Back(result); null when it passed nothing.
    public void OnNavigatedBack(object? result)
    {
    }

    public override Task OnCreatedAsync(CancellationToken cancellationToken) => LoadAsync(cancellationToken);
}
```

```csharp
// Opens the screen with "42" and waits until its OnCreatedAsync has finished.
await navigation.NavigateToAsync<OrderScreen>("42", saveHistory: true);

// The screen closes itself and hands "saved" to the screen below, which gets it in OnNavigatedBack.
await navigation.BackAsync(result: "saved");
```

`OnCreatedAsync`, `OnPauseAsync` and `OnDestroyAsync` are awaited by the asynchronous navigation methods,
and `LifetimeToken` is cancelled after `OnDestroyAsync`, so work started by the screen stops with it.
`NavigateTo`/`Back` stay synchronous and block on those hooks; a screen that awaits UI work must be opened
with the asynchronous methods.

`BackAsync` returns no value: the result travels to the screen below, not back to the caller. The full
order of hooks, including the rollback when `OnCreatedAsync` throws, is in the wiki:
[Navigation and fragments](http://192.168.31.136:3000/rustam/Keel/wiki/EN-navigation-fragments).

Both examples open `GreetingDialogViewModel` from `TitleViewModel` through `IDialogService` and bind the
returned string, so the dialog path is exercised by the sample applications, not only by tests.

## Overlays and picture-in-picture

An overlay is a view model shown on top of the content of `OverlayHost`, which is a panel in the root of the
window — or of the single view, where there are no windows at all. The same model can be a full-screen layer
and then a corner window, and `Update` moves it without recreating the view:

```csharp
// A call layer that covers the host, including a resize and a notch.
await overlays.ShowAsync<CallViewModel, object>(call, new OverlayOptions { Placement = OverlayPlacement.Fill });

// The same view and the same DataContext, now a draggable corner window that stays above other overlays.
overlays.Update(call, new OverlayOptions
{
    Placement = OverlayPlacement.BottomRight,
    Width = 220,
    Height = 140,
    Draggable = true,
    TopMost = true,
    Modal = false,
});

// The system back button on Android.
overlays.CloseTop();
```

| Piece | What it does |
|---|---|
| `OverlayPlacement` | `Fill`, `Center`, `Bottom`, `Left`, `Right` and the four corners |
| `Inset` | distance from the edge for the corner placements, `12` by default |
| `Draggable` | drag with a mouse or a finger; the layer stays inside the host and snaps to the nearest corner |
| `TopMost` | stays above the overlays opened later |
| `IgnoreSafeArea` | a notch or a system bar is respected by default and ignored on request |
| `Update` | new placement, size and flags for an open overlay, keeping its view |
| `CloseTop` | closes the top of the stack |
| `OverlayHost.Attach` | connects the host to the service when the application builds its own container |

System picture-in-picture is the platform addition on top of that: `IPictureInPictureHost` with
`IsSupported`, `TryEnter` and `Exit`. The core registers `UnsupportedPictureInPictureHost`, which reports
`false` on the desktop; `Keel.Avalonia.Android` and `Keel.Avalonia.iOS` replace it with the real thing. The
in-application corner overlay works everywhere, so an application keeps one code path and only asks the
system when `IsSupported` is true.

## Adaptive layout

One view, three shapes. `ResponsiveContent` picks a body from the width it is arranged into — compact below
600, normal from 600 to 1024, wide from 1024 — so a phone, a narrow window and a full desktop share the same
view and the same view model:

```xml
<views:ResponsiveContent>
    <views:ResponsiveContent.CompactContent>
        <Grid> one column </Grid>
    </views:ResponsiveContent.CompactContent>
    <views:ResponsiveContent.WideContent>
        <Grid> rail, list and content </Grid>
    </views:ResponsiveContent.WideContent>
</views:ResponsiveContent>
```

A class without its own body falls back to the next narrower one, so two bodies cover three classes. The
thresholds live in one shared place, so WPF and Avalonia switch at the same width; the class is exposed as
`SizeClass` for a style or a trigger, and the bodies swap on a resize and on a phone rotation without any
wiring.

## Packages

| Package | What it gives you |
|---|---|
| `Keel.Wpf` | the core (view models, fragments, navigation, messenger, commands, `[Observable]`, `[Command]`) plus `ConfigurableApplication`, view templates, `UiDispatcher`, `DialogHost` and the WPF property generator |
| `Keel.Avalonia` | the same core, plus the Avalonia layer and the Avalonia property generator |
| `Keel.Testing` | a view model test kit: a recording UI dispatcher, a dialog host that answers without a window, a navigation recorder, an overlay service without a host and the composition a test needs |

The test kit carries no copy of the core: it compiles against the `Keel.dll` that comes inside `Keel.Wpf` or
`Keel.Avalonia`, so the three packages are released with one version.

```csharp
// A view model test with no window system at all: the dispatcher queues work and the test drains it.
using var provider = TestServices.Build(services => services.AddScoped<OrderViewModel>());
var dispatcher = provider.GetRequiredService<RecordingUiDispatcher>();

var screen = provider.CreateScope().ServiceProvider.GetRequiredService<OrderViewModel>();
await screen.LoadAsync(CancellationToken.None);
dispatcher.RunPending();
```

Validation goes through data annotations, so a view model needs no extra package:

```csharp
public partial class OrderViewModel : ValidatableBase
{
    [Observable]
    [Required]
    [StringLength(20, MinimumLength = 3)]
    public partial string? Number { get; set; }
}

// Number = "ab"; → HasErrors, GetErrors("Number") and ErrorsChanged
```

## Trimming and NativeAOT

The core is annotated as AOT compatible: `[Observable]` and `[Command]` are compile-time, weak messenger
subscriptions fall back from `Expression.Compile` to `MethodInfo.CreateDelegate` when dynamic code is not
available, and trimming analysis runs as part of the build. What trimming cannot see through is the assembly
scan in `AddKeel`, so a trimmed application has to keep its view models and fragments rooted — the scanner is
the one place where the framework reflects over types it did not create itself.

## Building and testing

```bash
dotnet build
dotnet test tests/Keel.Tests/Keel.Tests.csproj
```

```bash
dotnet test tests/Keel.Avalonia.Tests/Keel.Avalonia.Tests.csproj   # headless Avalonia, any OS
```

```bash
dotnet test tests/Keel.Wpf.Tests/Keel.Wpf.Tests.csproj              # WPF layer, Windows only
```

```bash
dotnet test tests/Keel.Parity.Tests/Keel.Parity.Tests.csproj        # WPF/Avalonia source parity
dotnet test tests/Keel.Wpf.Generators.Tests/Keel.Wpf.Generators.Tests.csproj
dotnet test tests/Keel.Avalonia.Generators.Tests/Keel.Avalonia.Generators.Tests.csproj
```

```bash
# Reads the public surface of both platform source trees: a type or a member that exists in one package and
# not in the other fails the run, so "the same API on both platforms" stays checked and not assumed.
dotnet test tests/Keel.ApiParity.Tests/Keel.ApiParity.Tests.csproj
```

The samples have a deterministic startup check:

```bash
dotnet src/Example/WpfApp/bin/Release/net10.0-windows/WpfApp.dll --smoke
dotnet src/Example/AvaloniaApp/bin/Release/net10.0/AvaloniaApp.dll --smoke
```

Core and Avalonia tests run on any OS. The WPF layer needs the Windows desktop runtime, so its tests run
only on Windows; the projects themselves build on Linux and macOS through `EnableWindowsTargeting`
(already enabled in `Directory.Build.props`). Running the samples needs a desktop session.

## Release

Both packages share one version, stored in `build/Version.props`:

```bash
scripts/bump.sh patch           # 1.0.0 → 1.0.1, commits and tags v1.0.1
scripts/bump.sh 1.2.0 --push    # explicit version, commit, tag and push

./scripts/pack.sh               # Linux, macOS, Git Bash
pwsh ./build/pack.ps1           # Windows PowerShell 7; 5.1: powershell -NoProfile -File ./build/pack.ps1
```

The pack scripts build `Keel.Wpf` and `Keel.Avalonia` into `artifacts/` and verify the contents of both
packages: the core assembly, both generators, the XML docs, the README and the icon.

Pushing a `v*` tag publishes the packages to the Forgejo NuGet registry through
`scripts/publish.sh` and links them to the repository, so they appear under its Packages tab; running the
same script locally does the same, and `--skip-duplicate` makes a repeated run harmless.

## License

MIT — see [LICENSE](LICENSE).

## Platform packages

`Keel.Avalonia` and `Keel.Wpf` are the only packages: each one contains the core and adds what needs a window
system.

| Area | What you get |
|------|--------------|
| Composition | `AddKeelAvalonia()` / `AddKeelWpf()` inside `ConfigurableApplication.ConfigureServices` |
| Views | `IViewFactory` with `[View]` first, the `FooViewModel` → `FooView` convention second, a visible fallback view last; `UseKeelDataTemplates()` registers the templates |
| Windows | `IWindowService` opens a window around a view model in its own DI scope, modal or not, and disposes the scope with the window |
| Dialogs | `DialogService` runs the dialog in its own scope with the lifecycle hooks; the platform supplies the window (`IDialogHost`) |
| Converters | `InverseBool`, `NullToBool`, `StringEmptyToBool`, `EnumToBool`, `Compare`, `ByteSize`, `BoolToVisibility`, `NullToVisibility`, plus `{conv:...}` markup extensions |
| Behaviors | `EventToCommand`, `KeyBinding`, `Focus`, `SelectAllOnFocus`, `ScrollToEnd`, `EnterKeyCommand`, `DoubleClickCommand`, `LongPressCommand`, `DropFilesCommand` in both packages, plus `PasswordBoxBinding` (WPF) — all released when the element leaves the tree |
| Triggers | `When`, `DataTrigger`, `MultiDataTrigger`, `PropertyTrigger`, `EventTrigger`, `ConditionalStyle` in both packages, built on bindings only, no code evaluation |
| Properties | `[StyledProperty]`, `[DirectProperty]` and `[AttachedProperty]` for Avalonia; `[DependencyProperty]` and `[AttachedProperty]` for WPF. The property, hooks, flags and default value come from a partial member, and the generator ships inside the package |

### Same API in both packages

The packages expose the same types under the same namespaces, so the same C# and XAML works in either:

* `ConfigurableApplication` with `AppContainer`, `ViewModels`, `ConfigureServices` and `BuildContainer`;
* `Keel.Services.ViewFactory`, `WindowService`, `DialogHost`, `UiDispatcher`, `ViewModelTemplateSelector`;
* `Keel.Views.FallbackView`, `WindowView`, `ViewDataTemplate`;
* `Keel.Extensions.UseKeelDataTemplates()`;
* the behaviors, the triggers and the converters, with the same attached property names and accessors.

Differences are deliberate and few:

* `AddKeelAvalonia()` / `AddKeelWpf()` are the entry points into dependency injection.
* `[StyledProperty]` and `[DirectProperty]` exist only in Avalonia, `[DependencyProperty]` only in WPF;
  `[AttachedProperty]` exists in both. `BindsTwoWayByDefault` is WPF-only: Avalonia sets the mode on the binding.
* `PasswordBoxBinding` exists only in WPF: in Avalonia a `TextBox` binds `Text` and sets `PasswordChar`.
* `KeyBinding.Gesture` is parsed by the platform: `Ctrl+S` works in both, while the `KeyGesture` type is the
  platform one.

`UseKeelDataTemplates()` renders every view model found by the scan in both packages. A view model registered in
the container later gets a template in Avalonia at render time; in WPF assign `ViewModelTemplateSelector` to
`ContentTemplateSelector` for that spot, because WPF resolves implicit templates when the content is shown.

`tests/Keel.Parity.Tests` compares the two packages and fails when a name, an attached property or an accessor
starts to drift.
