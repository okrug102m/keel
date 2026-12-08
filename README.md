# Keel

[![build](https://github.com/okrug102m/Keel/actions/workflows/build.yml/badge.svg)](https://github.com/okrug102m/Keel/actions/workflows/build.yml)

**English** · [Русский](README.ru.md)

Keel is an MVVM framework for Avalonia. You write the view model of a screen and its markup; the framework
takes the plumbing: change notification, commands, a navigation stack, reusable parts of a screen, a message
channel, dialogs, windows and overlays.

Everything that can be computed at compile time is computed by a source generator: `[Observable]`, `[Command]`,
`[DependsOn]` and `[DesignData]` use no reflection at run time. `[View]` is resolved through the table the
generator writes (`IViewTable`); no reflective lookup by type name happens at run time. The
framework polls nothing on a timer, looks up no property by name and starts no background thread. The core
knows no operating system, so the screen code is the same on the desktop and on a phone.

The framework depends on `Avalonia`, `Microsoft.Extensions.DependencyInjection` and
`System.Security.Cryptography.ProtectedData`. `Keel.Avalonia` is self-contained: the core and both generators
travel inside it, so there is no separate core package. A head package carries its own assembly and depends on
`Keel.Avalonia`.

> **New in 5.4.0:** module registration with generated entry points, the fluent `IKeelModuleBuilder` with
> screen groups and filters, keyed view pairs with `KeyContent`, and `BindByName`. See
> [Modules and view binding](#modules-and-view-binding).

## Contents

1. [Install](#install)
2. [First screen](#first-screen)
3. [View model and view](#view-model-and-view)
4. [Typical tasks](#typical-tasks)
5. [Change notification](#change-notification)
6. [Commands](#commands)
7. [Validation](#validation)
8. [Collections](#collections)
9. [Busy state, errors and background work](#busy-state-errors-and-background-work)
10. [Navigation](#navigation)
11. [Fragments](#fragments)
12. [Message channel](#message-channel)
13. [Dialogs](#dialogs)
14. [Windows](#windows)
15. [Storage and settings](#storage-and-settings)
16. [Media cache](#media-cache)
17. [Overlays](#overlays)
18. [Notifications](#notifications)
19. [Background session](#background-session)
20. [Connectivity](#connectivity)
21. [Controls](#controls)
22. [Behaviors, triggers, converters](#behaviors-triggers-converters)
23. [Adaptive layout](#adaptive-layout)
24. [Threading](#threading)
25. [Modules and view binding](#modules-and-view-binding)
26. [Dependency injection](#dependency-injection)
27. [Startup settings](#startup-settings)
28. [Design-time data](#design-time-data)
29. [Testing](#testing)
30. [Trimming and NativeAOT](#trimming-and-nativeaot)
31. [Android and iOS](#android-and-ios)
32. [Web](#web)
33. [Samples and building](#samples-and-building)
34. [License](#license)

## Install

| Package | Target | Contents |
|---|---|---|
| `Keel.Avalonia` | `net10.0` | the core, the `[Observable]`/`[Command]` and `[StyledProperty]`/`[DirectProperty]`/`[AttachedProperty]` generators, `ConfigurableApplication`, view model ↔ view binding, controls, behaviors, triggers, converters |
| `Keel.Avalonia.Android` | `net10.0-android` | system picture-in-picture and notifications on Android; depends on `Keel.Avalonia` |
| `Keel.Notifications.Android` | `net10.0-android` | rich notifications: channels, the conversation layout, buttons, the inline reply, progress and a full-screen intent; depends on `Keel.Avalonia.Android` |
| `Keel.Avalonia.iOS` | `net10.0-ios` | system picture-in-picture and notifications on iOS; depends on `Keel.Avalonia` |
| `Keel.Avalonia.Web` | `net10.0-browser` | dialogs as overlays, browser capabilities, `localStorage`, the back button of the tab and Web Notifications; depends on `Keel.Avalonia` |

```bash
dotnet add package Keel.Avalonia
dotnet add package Keel.Avalonia.Android   # mobile ports: only for an Android head
dotnet add package Keel.Notifications.Android   # rich notifications on top of the Android head
dotnet add package Keel.Avalonia.iOS       # or for an iOS head
dotnet add package Keel.Avalonia.Web       # or for a WebAssembly head
```

The requirement is .NET 10. The mobile packages need the `android` and `ios` workloads. The web project builds
and packs without `wasm-tools`; the workload is only needed for a publish with native/AOT assets. The rest comes
along: `Avalonia` and `Microsoft.Extensions.DependencyInjection`.

## First screen

```xml
<!-- App.axaml: the application root, from the Keel.Avalonia assembly -->
<keel:ConfigurableApplication xmlns="https://github.com/avaloniaui"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:keel="clr-namespace:Keel;assembly=Keel.Avalonia"
    x:Class="MyApp.App">
    <Application.Styles>
        <FluentTheme />
    </Application.Styles>
</keel:ConfigurableApplication>
```

```csharp
// App.axaml.cs: base.OnFrameworkInitializationCompleted() builds the container
public partial class App : Keel.Hosting.ConfigurableApplication
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();

        this.UseKeelDataTemplates();

        var window = new MainWindow
        {
            DataContext = AppContainer!.GetRequiredService<MainWindowViewModel>()
        };

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = window;
        }
    }
}
```

The root of the window is one control: the screen, the overlays over it, the system back request and the
safe area.

```xml
<Window xmlns:views="clr-namespace:Keel.Views;assembly=Keel.Avalonia">
    <views:ApplicationRoot Content="{Binding Current}" />
</Window>
```

The same markup works for the single view of a phone (see "Android and iOS"): `ApplicationRoot` does not know
what it is placed in.

From here the two applications do not differ: the same view models, the same markup with the `keel`
namespace pointing at its own package.

## View model and view

A screen model inherits `ViewModel`, a view is an ordinary `UserControl`. The link is declared once, by an
attribute on the model:

```csharp
[View(typeof(HomeView))]
public sealed partial class HomeViewModel : ViewModel
{
    [Observable]
    public partial int Count { get; set; }
}
```

```xml
<UserControl x:Class="MyApp.Views.HomeView"
             xmlns:vm="clr-namespace:MyApp.ViewModels"
             x:DataType="vm:HomeViewModel">
    <TextBlock Text="{Binding Count}" />
</UserControl>
```

`x:DataType` is not decoration: Avalonia 12 compiles bindings by default, and a `{Binding}` whose type is not
known is a build error (`AVLN2100`). Keep that default — compiled bindings are checked by the compiler and
survive trimming; `x:DataType` on the root of the view is all a view needs, and a template inside
`ItemsControl.ItemTemplate` names the type of its item the same way. A project that cannot name the type of
some markup can go back to reflection with `AvaloniaUseCompiledBindingsByDefault=false`.

`UseKeelDataTemplates()` turns every pair into a `DataTemplate`, so a `HomeViewModel` renders `HomeView` in any
`ContentControl`. The pair comes from the table the registration generator writes from `[View]` at compile time:
the factory compares types and reads no attributes or type names at run time. A model without a pair gets a
visible `FallbackView` instead of a blank area.

## Typical tasks

Short recipes for everyday work. Full contracts, limits and platform differences live in the dedicated sections.

### 1. A property that notifies

```csharp
[Observable]
public partial int Count { get; set; }
```

The generator writes the field, the setter and the comparison with the previous value. A notification is raised
only when the value really changes.

### 2. A property computed from others

```csharp
[Observable]
public partial string? Query { get; set; }

[DependsOn(nameof(Query))]
public bool IsEmpty => string.IsNullOrEmpty(Query);
```

The dependency is declared once, on the dependent member. `[DependsOn]` reacts to any notification of the source,
including a manual `OnPropertyChanged` and a change inside a nested object that implements
`INotifyPropertyChanged`.

### 3. A command with `CanExecute`

```csharp
[Command(CanExecute = nameof(CanSave))]
private void Save() { ... }

public bool CanSave => !string.IsNullOrEmpty(Name);
```

`Save()` becomes the `SaveCommand` property; a method that returns `Task` becomes an `AsyncRelayCommand`. The
command is created on first access, and the predicate and the `CanExecute` refresh are generated too.

### 4. A screen and its template

```csharp
[View(typeof(HomeView))]
public sealed partial class HomeViewModel : ViewModel;
```

`UseKeelDataTemplates()` adds a template for every `[View]` pair; separate `DataTemplate` blocks in `App.axaml` are
not needed.

### 5. A long operation with busy state and an error

```csharp
public BusyState Loading { get; } = new(
  exception => $"Operation failed: {exception.Message}",
  exception => logger.LogWarning(exception, "request failed"));

[Command]
private Task LoadAsync(CancellationToken token) => Loading.RunAsync(LoadCoreAsync, token);

// <keel:BusyHost State="{Binding Loading}">
//   <ListView ItemsSource="{Binding Items}" />
// </keel:BusyHost>
```

The state of an operation is one object instead of an `IsBusy`/`Error` pair. Cancellation is not an error and never
reaches `Error`. The exception is kept for logging and for a view that needs it, while the text comes from a
formatter, so localization stays in the application.

### 6. A list that loads

```csharp
Items.ReplaceAll(await api.LoadAsync(token));
```

One replacement of the content raises one `Reset` event instead of a series of `Add`/`Remove`.

```xml
<ListView ItemsSource="{Binding Items}" />
```

### 7. A part inside a screen

```xml
<keel:TypeContent Data="{x:Type vm:ChartViewModel}" />
```

The container creates the part in the screen scope, and the view is chosen by its template. The part takes
constructor dependencies, lives exactly as long as the screen and is paused together with it.

### 8. A part telling the screen what happened

```csharp
// in the part:
[Command]
private void Open() => events.Publish(new OrderOpened(orderId));

// in the screen that shows it:
events.Subscribe<OrderOpened>(message =>
  navigation.NavigateTo<OrderViewModel>(message.Id.ToString(), saveHistory: true));
```

The part publishes an event, and the screen decides what to do with it. The subscription holds its target weakly
and falls away by itself when the screen is not released explicitly.

### 9. A dialog with a result

```csharp
public partial class GreetingViewModel : DialogViewModel<string>
{
    [Observable]
    public partial string? Name { get; set; }

    [Command]
    private void Accept() => Close(Name ?? string.Empty);

    [Command]
    private void Decline() => Cancel();
}

// in the screen:
var name = await dialogs.ShowAsync<GreetingViewModel, string>();
Status = name is null ? "cancelled" : $"hello, {name}";
```

A dialog is an ordinary model, and the caller awaits the result: a separate window, a close event and a
"result already read" flag are not needed.

### 10. A search box

```csharp
private readonly Debouncer _search = new();

partial void OnQueryChanged(string? value) =>
  _search.Debounce(TimeSpan.FromMilliseconds(300), () => Status = $"search: {value}");
```

One field lives for the life of the model. The deferred action returns to the thread that scheduled it.

### 11. Validation

```csharp
public partial class OrderViewModel : ValidatableBase
{
    [Observable]
    [Required]
    [StringLength(20, MinimumLength = 3)]
    public partial string? Number { get; set; }
}
```

`DataAnnotations` attributes are checked in the generated setter. The view does not need to know about
validation: Avalonia shows the errors itself.

```xml
<TextBox Text="{Binding Number, UpdateSourceTrigger=PropertyChanged}" />
```

### 12. A confirmation on top of the window

```csharp
var answer = await overlays.ShowAsync<ConfirmViewModel, bool>(
  new OverlayOptions { Placement = OverlayPlacement.Center, Width = 360 });
```

The question is shown as a layer above the content; a separate window and navigation to it are not needed.

## Change notification

`BindableBase` raises `PropertyChanged` when a setter reports a real change (`EqualityComparer<T>.Default`). A
generated `[Observable]` setter writes the field and uses cached event arguments, so a set does not allocate
them; a hand-written setter can use `SetProperty`. The property is one line; the generator writes the field and
the setter:

```csharp
public partial class ProgressViewModel : ViewModel
{
    [Observable]
    public partial double Progress { get; set; }
}
```

The hand-written form works too:

```csharp
private double _progress;

public double Progress
{
    get => _progress;
    set => SetProperty(ref _progress, value);
}
```

The second declaration form is a field: `[Observable] private double _progress = 0.5;` generates the
`Progress` property and keeps the initializer.

Reacting to a change without a separate property:

```csharp
[Observable]
public partial string? Query { get; set; }

partial void OnQueryChanged(string? value) => SearchCommand.NotifyCanExecuteChanged();
```

Several dependent members of one source:

```csharp
[Observable]
[Notifies(nameof(IsEmpty))]
[Notifies(nameof(ClearCommand))]
public partial string? Query { get; set; }

[Observable]
[DependsOn(nameof(Query), nameof(Items))]
public bool IsSearchEmpty => Items.Count == 0 && string.IsNullOrEmpty(Query);
```

`[Notifies]` sits on the source, `[DependsOn]` on the dependent member. Both names are checked at compile
time, so a typo is a build error instead of a silently dead binding. `[DependsOn]` also reacts to a manual
`OnPropertyChanged` and to changes inside a nested object that raises notifications itself.

A collection is a source too: `[DependsOn(nameof(Items))]` subscribes to `CollectionChanged` (and to
`INotifyPropertyChanged` for a collection that only raises that), so `Items.Add` refreshes `IsEmpty`, and
`ReplaceAll` refreshes it once instead of twice.

Subscriptions start at the first binding: the sources are connected when the object gets its first
`PropertyChanged` subscriber, and reading a command property does the same. A view that binds only a command
still follows the `[DependsOn]` sources of that command, so `CanExecute` stays current without any manual call.

An `ObservableRangeCollection<T>` is followed one level deeper: while a dependent member exists, the collection
watches the state of its items too, so a counter, a summary or a command computed over the rows follows a row
without a subscription of its own:

```csharp
public ObservableRangeCollection<ContactRow> Rows { get; } = [];

[DependsOn(nameof(Rows))]
public int SelectedCount => Rows.Count(row => row.IsSelected);

[DependsOn(nameof(Rows))]
private bool HasSelection => Rows.Any(row => row.IsSelected);

[Command(CanExecute = nameof(HasSelection))]
[DependsOn(nameof(Rows))]
private void ClearSelection() { /* ... */ }
```

Watching starts with the first dependent member and stops with the last, so a collection used only as an item
source pays nothing. The dependencies are one level deep: an item that holds another collection is not
followed. The computed member itself is still recomputed in full, and a change made on a background thread
arrives on that thread, like every other notification.

A bulk update of the rows raises one change per row, so a loop over the list makes that member recompute once
per row — a quadratic cost. `Batch()` collects the item changes and raises one at the end; the structure is not
deferred, so the view sees added and removed rows immediately:

```csharp
using (Rows.Batch())
{
    foreach (var row in Rows)
    {
        row.IsSelected = true;   // one notification for the whole loop
    }
}
```

## Commands

```csharp
public partial class EditorViewModel : ViewModel
{
    [Command]
    private void Save() { ... }                        // SaveCommand, RelayCommand

    [Command(CanExecute = nameof(CanRefresh))]
    private async Task RefreshAsync(CancellationToken token) => await api.LoadAsync(token);
    // RefreshCommand, AsyncRelayCommand; the CanRefresh predicate is refreshed for you

    [Command(WithCancelCommand = true)]
    private async Task ImportAsync(CancellationToken token) => ...;
    // ImportCommand and ImportCancelCommand

    public bool CanRefresh => !Loading.IsBusy;
}
```

A method takes no parameter or one parameter, plus an optional trailing `CancellationToken`. Returning `void`
gives a `RelayCommand`; `Task`, `Task<T>`, `ValueTask`, `ValueTask<T>` give an `AsyncRelayCommand`.

An `AsyncRelayCommand` starts the task and returns immediately, so a second click cannot start a parallel run.
A failure goes to `ExecutionFailed` and, when nobody listens, to `KeelRuntime.UnhandledError`, so a command
error is never lost. Cancellation goes nowhere: it is not a failure. The flags:

| Flag | Meaning |
|---|---|
| `CanExecute` | name of a `bool` property or method; for a command with a parameter, a method with the same parameter |
| `RequiresValid` | `CanExecute` also requires the view model to have no validation errors |
| `AllowConcurrent` | a call made while running starts another execution instead of being ignored |
| `RethrowOnTask` | the failure stays in the task instead of only reaching `ExecutionFailed` |
| `WithCancelCommand` | a `<Name>CancelCommand` is generated next to the command |

`RequiresValid` replaces a hand-written predicate and the `ErrorsChanged` subscription: the command turns
itself off while the form is invalid and re-evaluates on every validation change.

Without the generator a command is an ordinary field: `new RelayCommand(Save, () => CanSave)`.

Markup mistakes are caught by the compiler: a non-`partial` class, a method with two parameters or an unknown
name in `CanExecute` are diagnostics `KEEL001`…`KEEL053`.

## Validation

`ValidatableBase` implements `INotifyDataErrorInfo` over `System.ComponentModel.DataAnnotations` attributes.
The generated setter validates the property on every assignment, so the view shows the error immediately:

```csharp
public partial class OrderViewModel : ValidatableBase
{
    [Observable]
    [Required]
    [Range(1, 100)]
    public partial int Quantity { get; set; }

    [Observable]
    [RegularExpression(@"^\d{3}-\d{4}$", ErrorMessage = "Format: 123-4567")]
    public partial string? Code { get; set; }
}
```

Available from outside: `HasErrors`, `GetErrors("Quantity")`, the `ErrorsChanged` event,
`ValidateAllProperties()` for a check before saving and `ClearErrors()` after a reset.

The plan of a form — which members carry an attribute, how to read them and the attribute instances themselves —
is written at compile time for every `partial` view model. The setter therefore judges one value with
`Validator.TryValidateValue` over the generated attributes, and checking the whole form before saving iterates the
plan: a field costs no reflection at either end. A type the generator did not see keeps the reflected plan, and
both paths report the same messages (a test compares them). A class declared without `partial`, or one that
overrides `ValidationMembers` itself, keeps the reflected plan; nothing has to be opted into either way.

### The name a screen reader announces

A caption in the markup and an automation name are two copies of one text, and they drift. Name the member once:

```csharp
[Observable]
[Accessible("Order number")]
[Required]
public partial string? Number { get; set; }
```

The generator implements `IAccessibleNames` on the view model, `Field` asks its data context and the row carries
that name; the message the model reports becomes the help text. A view model without `[Accessible]` falls back to
the caption, so an existing screen gains accessibility by declaring nothing.

### Localized messages

A message is localized the way `DataAnnotations` always does it: a resource class and `nameof`. The IDE
completes the resource name, the compiler checks it, and the text arrives translated:

```csharp
[Observable]
[Required(
    ErrorMessageResourceType = typeof(AppResources),
    ErrorMessageResourceName = nameof(AppResources.ValidationNameRequired))]
public partial string? Name { get; set; }
```

Any validation attribute supports this pair, `[CompareWith]` included. Keel adds no localization of its own: no
keys, no resource files, no framework strings — the application owns the texts and the language switch.

Errors are stored as text, so a language switch needs one `ValidateAllProperties()` to repaint the form.

### A pair of fields

`[CompareWith]` keeps a confirmation in step with its source. The attribute sits on the member that shows the
error, and the generated setter revalidates it whenever the other member changes:

```csharp
[Observable]
public partial string? Password { get; set; }

[Observable]
[CompareWith(nameof(Password), ErrorMessage = "Passwords do not match")]
public partial string? Confirmation { get; set; }
```

Without a message the default names both members: `'Confirmation' must match 'Password'.` Changing either field
updates the error and `HasErrors`, so `[Command(RequiresValid = true)]` follows without further code. A validation
attribute belongs to the partial property: on an `[Observable]` field it would never run, which is reported as
`KEEL023`; an unknown name in `[CompareWith]` is `KEEL035`.

## Collections

`ObservableRangeCollection<T>` changes many items at once and raises one `Reset` instead of an event per item:

```csharp
public ObservableRangeCollection<Order> Orders { get; } = [];

Orders.ReplaceAll(loaded);      // everything replaced: one event
Orders.AddRange(more);          // a batch appended: one event
Orders.RemoveAll(order => order.IsExpired);
Orders.ApplySort(comparer);
```

Refreshing a list without losing the selection or the scroll is `SyncBy`: instances with the same key are
reused and only `Add`/`Remove`/`Move` are raised for the rows that change, never a `Reset`:

```csharp
// SelectedItem and the scroll stay where they were: the selected instance is the same object
Orders.SyncBy(loaded, order => order.Id, (existing, incoming) => existing.CopyFrom(incoming));
```

Collections must be changed on the UI thread — the framework does not wrap them and does not replace them.
The load reaches the model through `AsyncRelayCommand`, `BusyState.RunAsync` or `IUiDispatcher`; the thread
story ends there.

A feed does not keep a copy of the loading routine either:

```csharp
var feed = new PagedSource<Message>((offset, count, token) => api.MessagesAsync(offset, count, token));

await feed.LoadMoreAsync();   // adds the next page, drops a row an earlier page already brought
```

`Items` is the collection a view binds to, `HasMore` goes `false` after a page shorter than the size and
`RefreshAsync` empties it and loads the first page again. Two calls at once do not start two requests.

`PagedList` binds that source and carries the list boilerplate: it requests the next page near the end, calls
`AutoLoad` for the first one, forwards `ItemTemplate` and `SelectedItem`, and draws the empty, busy and error
states from the same control.

```xml
<keel:PagedList Source="{Binding Feed}" ItemTemplate="{StaticResource RowTemplate}">
    <keel:PagedList.EmptyContent>
        <keel:EmptyState IsActive="True" Title="Nothing here" />
    </keel:PagedList.EmptyContent>
</keel:PagedList>
```

`IsLoading`, `HasMore` and `IsEmpty` are readable from the control; `RetryCommand`, `BusyContent` and
`ErrorTemplate` work the same way as on `BusyHost`. The source still owns the rows and the loading state.

## Busy state, errors and background work

`BusyState` is the state of one operation, usually a property of the model:

```csharp
public BusyState Loading { get; } = new(
  exception => $"Operation failed: {exception.Message}",   // text for the user
  exception => logger.LogWarning(exception, "request failed"));   // where logging belongs

[Command]
private Task LoadAsync() => Loading.RunAsync(LoadCoreAsync);

[DependsOn(nameof(Loading), nameof(Items))]
public bool IsEmpty => !Loading.IsBusy && Items.Count == 0;
```

| Member | What it gives |
|---|---|
| `IsBusy` | `true` while at least one operation runs; nested calls are counted |
| `Error`, `Exception` | the text from the formatter and the exception itself |
| `RunAsync` | runs, clears the previous error, returns `false` on a failure or a cancellation |
| `onError` in the constructor | logging without a `catch` in every method |
| `ClearError()` | drops the error without running anything |

An operation that produces a value is `AsyncState<T>`: the same busy state plus the last successful
result. A failed refresh keeps the data, and a cancellation is not an error. When runs overlap, only the
last started run publishes its value; an older run that finishes later cannot replace it.

```csharp
public AsyncState<IReadOnlyList<Order>> Orders { get; } = new();

[Command]
private Task LoadAsync(CancellationToken token) =>
  Orders.RunAsync(async inner => await api.LoadAsync(inner), token);

// While a refresh runs the view still shows Orders.Value; a failure only sets Orders.Error.
[DependsOn(nameof(Orders))]
public bool IsEmpty => !Orders.HasValue || Orders.Value!.Count == 0;
```

`AsyncContent` is the four branches of that state in one tag: the screen, the busy layer, the error panel and
the empty placeholder. `IsEmpty` is the application's decision — for an `AsyncState<T>` it is usually
`HasValue && value is empty`; an error wins over "nothing here", and a run in progress wins over both.

```xml
<keel:AsyncContent State="{Binding Orders}" IsEmpty="{Binding IsEmpty}"
                  RetryCommand="{Binding RetryCommand}">
    <ListView ItemsSource="{Binding Orders.Value}" />
    <keel:AsyncContent.EmptyContent>
        <keel:EmptyState IsActive="True" Title="Nothing here" />
    </keel:AsyncContent.EmptyContent>
</keel:AsyncContent>
```

The global formatter and the single receiver of background failures are set once:

```csharp
// in ConfigureServices
services.ConfigureKeel(options =>
{
    options.ErrorText = exception => localizer["error", exception.Message];
    options.UnhandledError = exception => logger.LogError(exception, "background operation");
});
```

`KeelRuntime.ErrorText` and `KeelRuntime.UnhandledError` are the same settings applied directly, for an
application that builds its own container.

A task started without awaiting, whose exception is not lost:

```csharp
// [Command] Execute returns void, so starting work in the background is the normal case
LoadAsync().FireAndForget();

// a receiver for this call only
LoadAsync().FireAndForget(exception => Status = "failed");
```

A cancelled task is not a failure and reaches neither the receiver nor `UnhandledError`.

`LatestOperation` is for when only the newest run matters: a search box, a filter, a tab switch.

```csharp
private readonly LatestOperation _search = new();

partial void OnQueryChanged(string? value) => _search.Run(token => LoadAsync(value, token));
```

A new call cancels the previous one; a late completion of an older run neither clears the state of the new
one nor counts as a failure.

## Navigation

```csharp
navigation.NavigateTo<HomeViewModel>();                        // replace the history
navigation.NavigateTo<DetailsViewModel>(saveHistory: true);    // push on top, the screen below is paused
// With saveHistory: false the old history is cleared only after the new screen is created: a failed
// creation leaves the old screen current instead of an empty stack.
navigation.CanGoBack;
navigation.Back();                                             // destroy the top screen, resume the one below
navigation.Current;                                            // the current screen
```

```csharp
// A screen takes a parameter and receives the result of the screen that closed on top of it
await navigation.NavigateToAsync<OrderViewModel>(orderId, saveHistory: true);
await navigation.BackAsync(result: "saved");
```

```csharp
public partial class OrderViewModel : ViewModel, INavigationAware
{
    public string? OrderId { get; private set; }

    public void OnNavigatedTo(object? parameter) => OrderId = (string?)parameter;

    public void OnNavigatedFrom() { }

    public void OnNavigatedBack(object? result) => Status = (string?)result;
}
```

Every screen is resolved from its own DI scope, which is disposed with the screen, so scoped dependencies
(`IFragmentService`, `IMessengerService`, your own) live exactly as long as the screen. Pausing a screen pauses
its parts, resuming brings them back.

A screen with unsaved changes can refuse to leave: implement `INavigationGuard`, and `Back`, `NavigateTo`
and `NavigateToCached` ask it before anything changes. A refusal keeps the screen current and the stack
untouched.

```csharp
public sealed partial class EditorViewModel : ViewModel, INavigationGuard
{
    public Task<bool> CanLeaveAsync(CancellationToken cancellationToken = default) =>
      dialogs.ConfirmDiscardAsync(cancellationToken);
}
```

The synchronous `NavigateTo` and `Back` never block: when every hook finishes without suspending, the call is
complete on return, otherwise the navigation continues on its own and the call returns at once. Await
`NavigateToAsync` and `BackAsync` when the outcome matters — for example when a guard asks a question.
`OnCreatedAsync`, `OnPauseAsync` and `OnDestroyAsync` are awaited, and `LifetimeToken` is cancelled after
`OnDestroyAsync` — background work stops with the screen.

### A screen by name

A deep link, a menu entry or a restored session names a screen by text instead of its type:

```csharp
[Route("orders")]
public sealed partial class OrdersViewModel : ViewModel
{
}

var moved = await navigation.NavigateToAsync("orders", parameter, saveHistory: true);
```

The registration generator writes the route table of the assembly, and the generated registration puts it into
the container after `AddKeel`, so nothing has to be registered by hand. The lookup is a `switch` over string
literals — no scan at startup, no reflection. Two screens claiming one route and a `[Route]` on a type that is
not a screen are build errors (`KEEL050`, `KEEL051`). `NavigateToAsync("route")` answers `false` for an unknown
route or a screen that refused to leave, so a deep link never throws.

### A work area with its own stack

```csharp
public partial class ShellViewModel : ViewModel
{
    // Created in OnCreated: only then is the screen on the stack, and the nested stack is tied to it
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
    <!-- the rail and the list stay in the shell -->
    <keel:NavigationHost Grid.Column="2" Service="{Binding Workspace}" />
</Grid>
```

A nested stack follows its parent: pausing the shell pauses the current section and its parts, destroying the
shell destroys the whole nested stack together with the cache. `CanGoBack` and `Back()` work inside their own
stack.

### Sections without losing state

`NavigateToCached<T>` creates a screen once and returns the same instance on the next visit:

```csharp
workspace.NavigateToCached<ChatsViewModel>();     // OnCreated, the draft and the scroll live here
workspace.NavigateToCached<SettingsViewModel>();
workspace.NavigateToCached<ChatsViewModel>();     // the same instance: only OnResume

workspace.Cached;                                 // what the cache holds
workspace.RemoveCached<SettingsViewModel>();      // OnDestroy and the scope is released
workspace.ClearCache();
```

A cached screen does not enter the history: `Back()` from a normal screen returns to it and resumes it. The
cache key is the screen type; two screens of one type with different data are parts (`KeyContent`), not a
cached screen.

### The system back gesture

The back button of a phone, the back button of a mouse and `BrowserBack` walk one chain through `IBackRouter`:
the top overlay, then the nested stack of the current screen, then the root one. `ApplicationRoot` already
contains the handler; an application without it puts one line into the root of the window:

```xml
<views:BackRequestHandler />
```

When there is nothing left to close, the platform does what it would have done without the framework.
`TryGoBack()` is the same step without the exception.

## Fragments

A fragment is the model of a reusable part of a screen. It lives in the scope of the screen and is addressed in
two ways.

**By type** — one instance per type per screen:

```csharp
var chart = fragments.TypeFragment.GetOrCreate<ChartViewModel>();
fragments.TypeFragment.TryGet<ChartViewModel>(out var existing);
fragments.TypeFragment.Remove<ChartViewModel>();   // the next access creates a fresh one
```

```xml
<keel:TypeContent Data="{x:Type vm:ChartViewModel}" />
```

**By key** — a named slot that can hold different instances of one type:

```csharp
fragments.KeyFragment.CreateFragment<ChartViewModel>("Left", pointsA);   // arguments go to the constructor
fragments.KeyFragment.CreateFragment<ChartViewModel>("Right", pointsB);
fragments.KeyFragment.SetFragment("Right", another);                     // the previous one is destroyed
fragments.KeyFragment.RemoveFragment("Right");
```

```xml
<keel:KeyContent Key="Left" />
<keel:KeyContent Key="Right" />
```

| Need | Use |
|---|---|
| A part in a single instance (header, sidebar) | `TypeContent` + `GetOrCreate<T>()` |
| One type in two places with different data | `KeyContent` + `CreateFragment<T>(key, …)` |
| A ready instance from somewhere else | `KeyContent` + `SetFragment(key, instance)` |
| A list of identical items | not slots: `ItemsControl` and a collection |

The container builds the part: dependencies come from the constructor, data through `CreateFragment`. The
controls take the service from their `DataContext`, so a part belongs to the screen that shows it. One
instance cannot live in two places: a second attempt throws `InvalidOperationException`, otherwise `OnDestroy`
would run twice.

## Message channel

`IMessengerService` is one channel per screen scope. The message type is the whole contract:

```csharp
// in a screen: a weak subscription, a filter, an asynchronous handler, a request
_subscriptions.Add(messenger.Subscribe<OrderUpdated>(OnOrderUpdated));

_subscriptions.Add(messenger.Subscribe<FeatureMessage>(
  OnFiltered,
  new MessageSubscription<FeatureMessage> { Filter = message => message.Value % 2 == 0 }));

_subscriptions.Add(messenger.Subscribe<FeatureMessage>(
  OnMessageAsync,
  new MessageSubscription { Weak = false, DispatchToUi = true }));

_subscriptions.Add(messenger.Respond<LoadRequest, Order>(request => repository.Get(request.Id)));
```

```csharp
messenger.Publish(new OrderUpdated(order));                  // handlers on the calling thread
await messenger.PublishAsync(new OrderUpdated(order));      // waits for asynchronous handlers
var order = await messenger.RequestAsync<LoadRequest, Order>(new LoadRequest(42));
```

| Option | Meaning |
|---|---|
| `Weak` | the target is held weakly; a forgotten unsubscribe does not leak, dead subscriptions are pruned on publish |
| `Filter` | the handler receives only matching messages; `MessageSubscription<T>` passes them already typed |
| `DispatchToUi` | the handler runs on the UI thread |
| `Errors` | `Throw` collects failures into an `AggregateException`, `Ignore` lets one subscriber stay silent |

Closures in a weak subscription are rejected: such a delegate would be collected immediately. Subscribe a
method group (`OnOrderUpdated`) or turn `Weak` off. `DisposableBag` releases the subscriptions in `OnDestroy`.

A publish is synchronous and allocation-free while the channel has no asynchronous handler. `Publish` refuses
such a channel on the UI thread — waiting there would block the continuation of the handler — and throws
`InvalidOperationException`; use `PublishAsync` for it. Off the UI thread `Publish` waits for the async
handlers, so a background caller can still stay synchronous.

The thread model at a glance: synchronous handlers run on the calling thread; asynchronous handlers and
handlers with `DispatchToUi` are awaited with `ConfigureAwait(false)`. A background `Publish` therefore waits
only on its own thread and leaves the UI free, while a synchronous `DispatchToUi` handler published from the
UI thread runs inline instead of being marshalled to itself. `PublishAsync` never blocks the caller. A
`Publish` failure is reported to `KeelRuntime.UnhandledError` and then rethrown as an `AggregateException`; an
awaited `PublishAsync` exposes the failure as a faulted task, so use `FireAndForget` when nobody awaits it.

`IApplicationMessenger` is the second channel, a singleton: a message that has to outlive a screen — a sign-out,
a theme change, a connection that came back — is published there and reaches a subscriber of another screen.
The subscription rules are the same.

```csharp
// A screen subscribes to an application-wide message.
_subscriptions.Add(application.Subscribe<SignedOut>(OnSignedOut));

// Any screen publishes it.
application.Publish(new SignedOut());
```

A subscription can be declared by an attribute, and then the screen owns it:

```csharp
// The generator subscribes when the screen is created and releases the subscription in OnDestroy.
[MessageHandler]
private void OnOrderUpdated(OrderUpdated message) => ...;

// The application channel and the UI thread come from the attribute.
[MessageHandler(Scope = MessageScope.Application, DispatchToUi = true)]
private Task OnSignedOut(SignedOut message, CancellationToken token) => ...;

// A publish after a successful command: a failure sends nothing.
[Command]
[Publishes(typeof(OrderSaved))]
private Task SaveAsync(CancellationToken token) => repository.SaveAsync(token);
```

A synchronous handler is weak by default, an asynchronous one is strong (its state cannot be collected),
and both are released with the screen. Handlers work on screens, fragments, dialogs and windows — wherever
the container creates the object.

## Dialogs

A dialog is a model with a typed result:

```csharp
public partial class GreetingViewModel : DialogViewModel<string>
{
    [Observable]
    public partial string? Name { get; set; }

    [Command]
    private void Accept() => Close(Name ?? string.Empty);

    [Command]
    private void Decline() => Cancel();
}
```

```csharp
// The caller awaits the result: null means the dialog was cancelled or closed by its X
var name = await dialogs.ShowAsync<GreetingViewModel, string>(cancellationToken);
```

`DialogService` creates the dialog in its own scope, runs `OnCreated`/`OnDestroy` and shows it through the
platform `IDialogHost`. A window draws `DialogHost`; where there are no windows, dialogs go through overlays.
`DialogHost` marshals window creation, its close subscription and `Show`/`ShowDialog` through `IUiDispatcher`, so
`IDialogService.ShowAsync` is safe from a background thread.
with one registration:

```csharp
services.Replace(ServiceDescriptor.Singleton<IDialogHost, OverlayDialogHost>());
```

### A dialog by name

A menu entry, a shortcut or a restored session names a dialog by text and gets the result boxed:

```csharp
[Dialog("confirm-discard")]
public partial class ConfirmDiscardViewModel : DialogViewModel<bool>
{
}

var answer = await dialogs.ShowAsync("confirm-discard");   // object? — null when cancelled

// A type known at run time goes through the same path
var value = await dialogs.ShowAsync(typeof(GreetingViewModel));
```

The generator writes the dialog table of the assembly and registers it after `AddKeel`, the same way as
`[Route]`. Two dialogs claiming one name (`KEEL052`) and `[Dialog]` on a type that does not derive from
`DialogViewModel<TResult>` (`KEEL053`) are build errors — a dialog carries its result, so a plain screen cannot
be one. The typed call `ShowAsync<TDialog, TResult>` is unchanged: both paths share the scope, the lifetime
hooks and the host, and only the way the caller names the result differs.

## Windows

```csharp
// A window around a model: the await completes when the user closes it
await windows.ShowAsync<AboutViewModel>();

// A window with options that remembers its size and position
await windows.ShowAsync<DetailsViewModel>(new WindowOptions
{
    Id = "details",
    Title = "Details",
    Width = 640,
    Height = 480,
    RememberPlacement = true,
    Placement = WindowPlacement.CenterOwner,
});

// A modal window that returns a result
var answer = await windows.ShowDialogAsync<bool>(new ConfirmViewModel(), new WindowOptions { Modal = true });

// Close a window from code and see what is open
windows.Close(viewModel, result: true);
windows.OpenWindows;
```

The title is optional: a model that implements `IWindowTitle` names its window itself. A model created outside
the container works too: `ShowAsync(viewModel)` gives it the window scope and calls `OnCreated`/`OnDestroy`. A
non-empty `Id` raises the window that is already open instead of opening a second one. `SizeToContent` treats
`Width`/`Height` as a maximum.

Window positions are kept by `IWindowPlacementStore`; by default it is JSON in the application data folder,
falling back to the temporary folder. Saving never throws: on failure the window opens where it would have
opened without the store.

On a platform without windows — a phone — `IsSupported` reports `false` and `ShowAsync`/`ShowDialogAsync`
throw `NotSupportedException` with a hint about what to use instead. Nothing fails inside Avalonia, and one
view model works both on the desktop and on a phone:

```csharp
if (windows.IsSupported)
{
    await windows.ShowAsync<AboutViewModel>();
}
else
{
    await overlays.ShowAsync<AboutViewModel, object>(new OverlayOptions { Modal = true });
}
```

## Storage and settings

A screen rarely starts from nothing: it reads a file, keeps a setting or fills a cache. Two ports cover that,
and the head decides where the bytes really land:

* `IAppStorage` — files under three roots, `AppData`, `Cache` and `Temporary`, by a relative key:
  `ReadTextAsync`, `WriteTextAsync`, `TryWriteAsync`, `ExistsAsync`, `DeleteAsync` and `ListAsync`;
* `ISettingsStore` — a value of any type as JSON under a key: `GetAsync<T>`, `SetAsync<T>` and `RemoveAsync`,
  with the schema version of the store next to the value.

```csharp
public sealed record Draft(string Text, int Caret);

public partial class EditorViewModel(IAppStorage storage, ISettingsStore settings) : ViewModel
{
    public async Task OpenAsync(CancellationToken cancellationToken)
    {
        // A key is relative and may contain folders; a missing file is null, not an exception.
        var text = await storage.ReadTextAsync(AppStorageRoot.AppData, "drafts/one.txt", cancellationToken);

        // A missing document, a broken one and a document of another version all give default.
        var draft = await settings.GetAsync<Draft>("editor/draft", cancellationToken);
    }
}
```

Neither port throws because a file is absent, unreadable or read-only: a read answers `null` (`default` for a
setting), a delete answers `false`, and a write completes. `TryWriteAsync` is what tells a caller that nothing
was saved — a read-only folder, a full disk and a private window answer `false`:

```csharp
if (!await storage.TryWriteAsync(AppStorageRoot.AppData, "drafts/one.txt", text, cancellationToken))
{
    Status = "The draft was not saved: the folder is read-only or the disk is full.";
}
```

`WriteTextAsync` delegates to `TryWriteAsync` and ignores the answer. The file implementation writes a temporary
file next to the target and renames it over the target, so a reader never sees half a document; on Unix the file
gets the `0600` mode. A refused create or rename is the `false` of `TryWriteAsync`. The web implementation keeps
the same documents in `localStorage`; a full quota or a private window is `false` there as well, so a setting
written on the desktop has the same shape in a page.

### Application folders

Every folder Keel creates starts with the application name, so two applications built on Keel on one machine
keep their settings, window positions and cache apart. Both startup forms name it once:

```csharp
services.AddKeelAvalonia(options => options.ApplicationName = "Knot");

// When the types come from the generated registration:
services.ConfigureKeel(options => options.ApplicationName = "Knot");
```

The name is a folder name: not empty, not padded with whitespace, without path separators and without the
characters `< > : " / \ | ? *` or control characters. A value that breaks the rule throws
`ArgumentException` while the options are filled, so a typo fails at startup rather than deep in a write.

When `ApplicationName` is not set, Keel takes the name of the entry assembly
(`Assembly.GetEntryAssembly()?.GetName().Name`), and `"Keel"` when even that is empty — a test host, a
container or a trimmed single file may have no name. The assembly name is the default on purpose: an
application that names its assembly gets its own folders without a line of startup code, and one that shares
an assembly name with another can still tell them apart through the option.

| What | Root | Path |
|---|---|---|
| Settings and secrets | `ApplicationData` | `<application data>/<application name>/` |
| Window positions | `ApplicationData` | `<application data>/<application name>/window-placements.json` |
| Media cache | `LocalApplicationData` | `<local application data>/<application name>/media-cache/` |
| Temporary files | the temporary folder | `<temp>/<application name>/Temporary/` |

The media cache is in the local folder, not the roaming one: a roaming profile would copy it at every logon,
and the bytes can be downloaded again. An empty answer of the platform falls back to the temporary folder
instead of writing next to the binary.

The default builders take the name explicitly when an application builds a path itself:
`FileAppStorage.CreateDefault("Knot")`, `FileMediaBlobStore.CreateDefault("Knot")` and
`JsonWindowPlacementStore.CreateDefault("Knot")`. A constructor with explicit folders or a file path takes the
same arguments.

Keel does not read `%APPDATA%\Keel` or `%LOCALAPPDATA%\Keel`: application folders start empty, settings fall
back to their defaults and the media cache is downloaded again. A silent move of a user's files would be worse
than a lost cache.

| | Desktop | Android | iOS | Web |
|---|---|---|---|---|
| Folders | application data, local cache, temporary, all under the application name | `FilesDir`, `CacheDir` | sandbox folders of the application | `localStorage`; a root is a prefix of the key |
| `AddKeelAvalonia` / `AddKeelAndroid` | `FileAppStorage`, `FileSettingsStore` | the same over the folders of the activity | the same | — |
| `AddKeelWeb` | — | — | — | `WebAppStorage`, `WebSettingsStore` over `IWebStorage` |

A trimmed or NativeAOT application passes the context of its own types, so the store needs no reflection:

```csharp
services.AddSingleton<ISettingsStore>(provider =>
  new FileSettingsStore(provider.GetRequiredService<IAppStorage>(), AppJsonContext.Default));
```

The version of the store is the version of the shape: raise it when a setting changes, and documents with
another schema version are read as absent instead of as half-correct values. Window positions are not a setting of this store: they
keep their own `IWindowPlacementStore`, which is synchronous because a window is placed while it is created.

### Secrets

A session token, a refresh key and a password are not settings: `ISecureStore` keeps them in the place the
platform protects, and the contract has no platform type in it:

```csharp
public sealed partial class SignInViewModel(ISecureStore secrets, IAuthApi api) : ViewModel
{
    public async Task SignInAsync(string login, string password, CancellationToken cancellationToken)
    {
        if (!secrets.IsSupported)
        {
            // This head cannot protect a value; keep it in memory and ask again next time.
            return;
        }

        var token = await api.SignInAsync(login, password, cancellationToken);
        await secrets.SetAsync("session", token, cancellationToken);
    }
}
```

Every member answers the same way on every platform: a missing value is `null`, a broken payload and a refusal
of the platform are `null` too, and only a cancelled call and an invalid key raise. A head without a mechanism
reports `IsSupported = false` and keeps nothing, so an application is not broken by the absence of a secure
store. `TrySetAsync` reports whether the secret was really kept — a head without a mechanism, a protector that
answered `null` and a platform that refused the write answer `false`:

```csharp
var kept = await secrets.TrySetAsync("session", token, cancellationToken);

if (!kept)
{
    // The next launch will not have the token: say so instead of promising a remembered session.
    Status = "The session cannot be remembered on this device.";
}
```

`SetAsync` delegates to `TrySetAsync` and ignores the answer. This is not the system settings of a platform
(`NSUserDefaults`, `Preferences`) and not a general key-value store: settings belong to `ISettingsStore`.

A page has one more condition than a head: `crypto.subtle` exists only in a secure context, so a page served over
`http://` from a host other than `localhost` has no WebCrypto. `WebCryptoSecretProtector.IsSupported` asks the
page and answers `false` until the bridge is imported — there is no secure store in an insecure context, and
`TrySetAsync` reports that the value was not kept instead of promising a token the next launch will not have.

| Head | Mechanism | Where the value lives | Limitation |
|---|---|---|---|
| Windows | DPAPI, `CurrentUser` | a file under `<application data>/<application name>/secrets` | a payload of another account or machine is unreadable |
| macOS | Keychain, generic password | the login Keychain, one item per key | a locked Keychain reads as absent |
| Linux | no encryption | a file under `<application data>/<application name>/secrets` with the `0600` mode | a disk image, a root shell or a backup of the home folder contains the secret |
| Android | Keystore, AES-GCM | the private folder of the application | a Keystore entry removed by the user loses the value |
| iOS | Keychain, generic password | the Keychain | a locked device reads as absent |
| Web | WebCrypto, AES-GCM | `localStorage`; a non-extractable key in IndexedDB | a script of the same origin owns the key; a copy of the storage alone opens nothing |

`AddKeelAvalonia`, `AddKeelAndroid`, `AddKeelIos` and `AddKeelWeb` register the store of the head. The
mechanisms that encrypt the bytes are `ISecretProtector` implementations over `ProtectedSecretStore`; the two
Keychain heads implement `ISecureStore` directly, because the system keeps the value itself. A head that needs
another mechanism — `libsecret` on Linux, a hardware token, a vault of the company — registers its own:

```csharp
services.Replace(ServiceDescriptor.Singleton<ISecureStore>(new LibsecretSecureStore()));
```

## Media cache

The bytes of downloaded media — a preview, an original, an animation — are kept on disk by
`IMediaBlobStore`, so after a restart, a change of container or an eviction from the memory cache the same
file is not downloaded again:

```csharp
public sealed partial class FeedViewModel(IMediaBlobStore blobs, IMediaApi api) : ViewModel
{
    [Command]
    private async Task<Bitmap> LoadAsync(string fileId, CancellationToken token)
    {
        var key = fileId + "|preview";   // the variant is a part of the key

        if (await blobs.GetAsync(key, token) is { } cached)
        {
            return Decode(cached);       // a hit: no request and no wait for the network
        }

        var bytes = await api.PreviewAsync(fileId, token);
        await blobs.SetAsync(key, bytes, token);

        return Decode(bytes);
    }
}
```

| Member | Meaning |
|---|---|
| `IsSupported` | whether the head keeps the bytes at all; `false` on a page and in the bare core |
| `GetAsync` | the bytes of the key, or `null` when nothing is stored or the record cannot be read |
| `SetAsync` | stores the bytes, replacing the previous record; an empty key or empty bytes are ignored |
| `TryWriteAsync` | stores the bytes and answers whether they were kept; `false` when nothing was stored |
| `RemoveAsync`, `ClearAsync` | drops one record or every record |
| `GetSizeAsync` | occupied bytes, answered from the index without reading the records |

The core registers `NoopMediaBlobStore`, so the port is present on every head. `AddKeelAvalonia` puts
`FileMediaBlobStore` in place of that stub as a singleton; another folder or budget goes in through
`services.Replace`, and the desktop and the phone get the same implementation. A registration the application
made itself is not touched by the framework:

```csharp
services.Replace(ServiceDescriptor.Singleton<IMediaBlobStore>(
    new FileMediaBlobStore(Path.Combine(root, "media"), 64L * 1024 * 1024)));
```

* **Where.** `<local application data>/<application name>/media-cache`; `Folder` and `BudgetBytes` report the choice.
* **Names.** The file name is the SHA-256 of the key: the key comes from the server, and a path is never
  built from a server string. The variant belongs to the key, so `fileId|preview` and `fileId|original` are
  two records and never replace each other.
* **Writing.** The bytes go to a `*.tmp` file and are renamed, so a reader sees either the old record or the
  new one, never half of it.
* **Budget and LRU.** 256 MB by default. Above the budget the records written longest ago leave first;
  reading a record does not move it, so a hit never writes to the disk.
* **Restart.** The index is restored from the folder at the first call: the sizes from the files, the
  eviction order from the time of the last write. Empty, truncated and unreadable records are dropped, and a
  `*.tmp` file older than an hour is deleted — a fresh one belongs to a write that is about to be renamed.
* **Single flight.** Concurrent reads and concurrent writes of one key share one disk operation: the second
  caller waits for the same task. A write of a key that is already being written is dropped: it carries the
  same media.
* **Nothing throws.** A missing, read-only or unwritable folder only means the bytes are downloaded again.
  Cancellation stops the wait of the caller, not the shared operation.
* **What is not cached.** The store keeps exactly what the application passes. Encrypted or secret files,
  one-off service answers and everything the server marks as private do not go there: the choice belongs to
  the application, the store has no policy of its own.

A page has no file system: `AddKeelWeb` leaves `NoopMediaBlobStore` in the container, so `IsSupported` is
`false`, a read answers `null` and a write answers `false`. That is a normal answer, not an error — take the
port as a required dependency and check the flag instead of asking for the service:

```csharp
if (!blobs.IsSupported || !await blobs.TryWriteAsync(key, bytes, token))
{
    // nothing was kept: the next start downloads again
}
```

A cache the application registers before or after `AddKeelWeb` — an IndexedDB one, for example — stays: the
head replaces only the registration Keel itself made, never a registration of the application.

## Overlays

An overlay is a model on top of the content of `OverlayHost`, a panel in the root of a window or of the single
view. The same instance can be a full-screen layer and then a corner window, and `Update` moves it without
recreating the view:

```xml
<keel:OverlayHost>
    <Grid> the ordinary application content </Grid>
</keel:OverlayHost>
```

```csharp
// A full-screen layer that respects a resize and the camera cutout
await overlays.ShowAsync<CallViewModel, object>(call, new OverlayOptions { Placement = OverlayPlacement.Fill });

// The same instance and the same view, as a draggable corner window
overlays.Update(call, new OverlayOptions
{
    Placement = OverlayPlacement.BottomRight,
    Width = 220,
    Height = 140,
    Draggable = true,
    TopMost = true,
    Modal = false,
});

overlays.CloseTop();   // the system back button on Android
```

Options can be declared once on the view model instead of at every call site:

```csharp
[Overlay(Placement = OverlayPlacement.BottomRight, Width = 220, Height = 140, Draggable = true, Modal = false)]
public sealed partial class CallViewModel : ViewModel;

// No explicit options: the attribute supplies them
await overlays.ShowAsync<CallViewModel, object>();
```

| Option | Meaning |
|---|---|
| `Placement` | `Fill`, `Center`, `Bottom`, `Left`, `Right` and the four corners |
| `Inset` | distance from the edge for the corners, 12 by default |
| `Draggable` | drag with a mouse or a finger; the layer snaps to the nearest corner |
| `TopMost` | stays above the overlays opened later |
| `IgnoreSafeArea` | a cutout and system bars are respected by default |
| `Modal`, `CloseOnEscape`, `CloseOnClickOutside` | how it closes and whether it blocks input |
| `Update` | new options for an open overlay, keeping its view |
| `CloseTop` | closes the top of the stack |

The application decides how a modal overlay dims what is behind it: `Backdrop` of the root is the brush of that
layer, transparent by default, so Keel never imposes a colour:

```xml
<views:ApplicationRoot Content="{Binding Current}" Backdrop="#66000000" />
```

There can be more than one host: a screen with its own `OverlayHost` draws the overlays while it is in the
tree, and when it leaves, the service returns to the root host and the next overlay goes there.

System picture-in-picture is the addition on top: `IPictureInPictureHost` with `IsSupported`, `TryEnter`,
`Exit`. The desktop registers a stub that reports `false`; `Keel.Avalonia.Android` and `Keel.Avalonia.iOS`
replace it with the real thing. The corner overlay works everywhere, so the application keeps one code path
and asks the system only when `IsSupported` is true.

## Notifications

A system notification is the message the user sees while the application is in the background; opening it
brings them back with whatever the application put into it:

```csharp
public partial class InboxViewModel : ViewModel
{
    private readonly INotificationService _notifications;

    public InboxViewModel(INotificationService notifications) => _notifications = notifications;

    [Command]
    private async Task NotifyAsync(CancellationToken token)
    {
        if (!await _notifications.RequestPermissionAsync(token))
        {
            return;   // a refusal is not an error: the application keeps working
        }

        await _notifications.ShowAsync(
            new NotificationMessage("chat.42", "Ann", "Are you there?", Payload: "chat/42"),
            token);
    }
}
```

| Member | Meaning |
|---|---|
| `IsSupported` | whether the platform has system notifications |
| `RequestPermissionAsync` | asks once; a refusal reports `false` |
| `ShowAsync` | shows a notification or replaces the one with the same `Id` |
| `CancelAsync`, `CancelAllAsync` | removes one or all of them |
| `TakeActivation` | the tap that started the application (cold start), once |
| `Activated` | a tap while the application is running |

The core and the desktop packages register `NoopNotificationService`: `IsSupported` is `false` and every call
does nothing. The mobile packages replace it with the real implementation; your own goes in through
`services.Replace(...)`, because the framework never raises a notification by itself.

The payload is your string and the framework does not parse it. The usual link is a route in `Payload` plus a
navigation on `TakeActivation` from the screen or from the application start.

### Permissions

A notification is one permission among several, and `RequestPermissionAsync` answers it with one boolean. A
screen that uses the microphone or the camera, and a screen that has to tell "refused, you may retry" from
"refused for good", asks `IPermissionService` instead:

```csharp
public partial class CallViewModel : ViewModel
{
    private readonly IPermissionService _permissions;

    public CallViewModel(IPermissionService permissions) => _permissions = permissions;

    [Command]
    private async Task CallAsync(CancellationToken token)
    {
        switch (await _permissions.RequestAsync(Capability.Microphone | Capability.Camera, token))
        {
            case PermissionResult.Granted:
                break;
            case PermissionResult.Denied:
                // the dialog can be shown again: explain what the call needs and ask once more
                break;
            case PermissionResult.PermanentlyDenied:
                // the system will not ask again: send the user to the settings of the application
                break;
            case PermissionResult.NotSupported:
                // nothing to ask here: the browser asks while getUserMedia runs, or the platform has no request
                break;
        }
    }
}
```

| Result | Meaning |
|---|---|
| `Granted` | the platform allows it now |
| `Denied` | refused; asking again may show the dialog of the system |
| `PermanentlyDenied` | refused for good; only the settings of the system change it |
| `NotSupported` | the platform has no such request, and this answer cannot become a permission |

A request for several flags reports the worst answer of them — a granted microphone does not make up for a
refused camera — and stops at `PermanentlyDenied` and `NotSupported`, because neither can improve.

| Platform | Notifications | Camera, microphone | Anything else |
|---|---|---|---|
| Desktop (`AddKeelAvalonia`) | `Granted` | `Granted` | `Granted`: nothing is asked before use |
| Android (`AddKeelAndroid`) | runtime permission since Android 13, `Granted` below | runtime permission | `Granted`: no runtime permission exists |
| iOS (`AddKeelIos`) | `UNUserNotificationCenter` | AVFoundation | `Granted`: no runtime authorization exists |
| Web (`AddKeelWeb`) | Permissions API of the page | `NotSupported`: the browser asks while `getUserMedia` runs | `Granted` |
| Core alone | `NotSupported` | `NotSupported` | `NotSupported` |

`Denied` appears where the system allows a second dialog — Android while
`ShouldShowRequestPermissionRationale` is true. iOS and a page report every refusal as `PermanentlyDenied`,
because neither asks twice.

`INotificationService.RequestPermissionAsync` asks the same question about notifications only and returns one
boolean. The two answers cannot disagree — both end in the same setting of the system.

**Android.** Declare the permissions in the manifest and forward the answer of the dialog from the activity:

```xml
<uses-permission android:name="android.permission.RECORD_AUDIO" />
<uses-permission android:name="android.permission.CAMERA" />
<uses-permission android:name="android.permission.POST_NOTIFICATIONS" />
```

```csharp
public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
{
    base.OnRequestPermissionsResult(requestCode, permissions, grantResults);

    if (_permissions?.HandleResult(requestCode, grantResults) != true)
    {
        _notifications?.OnPermissionResult(grantResults.Length > 0 && grantResults[0] == Permission.Granted);
    }
}
```

`AndroidPermissionService` waits for `HandleResult`, and each port recognizes its own request code, so one
answer reaches exactly one service.

**iOS.** `NSMicrophoneUsageDescription` and `NSCameraUsageDescription` are required in `Info.plist`: without the
text the application terminates at the first request. A refusal on this head is always `PermanentlyDenied`.

**Web.** Notifications are asked through the Permissions API of the page: a state of `denied` is
`PermanentlyDenied`, because the browser shows the dialog again only after the user changes the setting of the
site. The camera and the microphone are `NotSupported`: the dialog appears while `getUserMedia` runs, so its
answer is the stream or the exception of that call.

A permission is not a declaration: `ICapabilityService` may declare no camera action at all while
`RequestAsync(Capability.Camera)` still asks the user, because the question is about the device, not about a
Keel control.

### Rich notifications on Android

The core port carries a title, a body, a payload and a silence flag — nothing else, because it has to mean the
same on every platform. Channels, buttons, an inline reply, an avatar, grouping, a progress bar and a
full-screen intent are the model of Android, so they live in `Keel.Notifications.Android` and cost nothing to an
application that never asks for them:

* the core port is enough for "show this and bring the user back": a chat message, a finished download, a
  reminder;
* the package is needed when the notification is a conversation (`MessagingStyle`), when it carries buttons the
  user taps without opening the application, a reply field inside the shade, a progress bar, a group or a
  full-screen notification of a call.

The package is registered next to the Android head, with the activity both of them are bound to:

```csharp
protected override void ConfigureServices(IServiceCollection services)
{
    services.AddKeelAndroid(MainActivity.Current!);
    services.AddKeelRichNotifications(MainActivity.Current!);
}
```

`AddKeelRichNotifications` leaves a registration of `IRichNotificationService` the application made itself in
place, before or after the call, like every port of Keel.

```csharp
public partial class ChatViewModel : ViewModel
{
    private readonly IRichNotificationService _rich;

    public ChatViewModel(IRichNotificationService rich) => _rich = rich;

    [Command]
    private async Task NotifyAsync(CancellationToken token)
    {
        await _rich.ShowAsync(
            new RichNotification(
                "chat.42",
                new RichNotificationChannel("chat", "Chat", "Messages of the team", RichNotificationImportance.High),
                Title: "Ann",
                Text: "Are you there?",
                SubText: "2 unread",
                Person: new RichNotificationPerson("Ann"),
                GroupKey: "chat",
                Actions:
                [
                    new RichNotificationAction("open", "Open"),
                    new RichNotificationAction("mute", "Mute", Payload: "chat/42/mute"),
                ],
                ReplyAction: new RichNotificationReply("chat-reply", "Reply"),
                OnlyAlertOnce: true,
                TimeoutAfter: TimeSpan.FromMinutes(30),
                Payload: "chat/42"),
            token);
    }
}
```

| Part of the model | What Android does with it |
|---|---|
| `Channel` | one setting in the system settings, created on the first notification and never lowered |
| `Person` | switches the layout to `MessagingStyle`: the name heads the message, the avatar stands beside it |
| `Avatar`, `SubText`, `GroupKey` | the large icon, the third line and the group of the shade |
| `Actions` | buttons; three at most, and the reply takes one of the places |
| `ReplyAction` | a `RemoteInput` with a text field inside the shade |
| `FullScreenIntent` | opens the activity over the lock screen, like a call |
| `Progress` | a progress bar; `Current` is clamped into `0..Max` |
| `OnlyAlertOnce`, `TimeoutAfter` | an update without a second sound, and a notification that removes itself |
| `Payload` | comes back through `TakeActivation` and `Activated` of `INotificationService` |

A tap on the notification goes through the same route as a plain one: the intent carries the extras
`AndroidNotificationService.HandleIntent` reads, so the navigation of the application is written once for both
ports. A tap on a button is also a way back in — the same activation — and additionally raises
`IRichNotificationService.ActionInvoked` with the action identifier, its payload and the payload of the
notification. A button of a cold start is not lost either: the tap is kept and `ActionInvoked` hands it to the
first subscriber, while the core keeps the same tap as an activation. The inline reply never opens the activity:
it raises `ReplyReceived` with the text and the key of `RichNotificationReply`.

Android 13 asks for `POST_NOTIFICATIONS`, and `INotificationService.RequestPermissionAsync` or
`IPermissionService.RequestAsync(Capability.Notifications)` already answers that question. A full-screen
notification needs `USE_FULL_SCREEN_INTENT`; on Android 14 the system grants it by default only to calling and
alarm applications, so a notification of another kind needs the special access of the application
(Settings → Apps → Special access → Full screen notifications). Both permissions are declared by the
application, not by the package:

```xml
<uses-permission android:name="android.permission.POST_NOTIFICATIONS" />
<uses-permission android:name="android.permission.USE_FULL_SCREEN_INTENT" />
```

The limits are the ones of the platform, applied before anything reaches it:

* a channel is created once. Android does not let an application lower its importance afterwards, and raising it
  works only while the user has not changed the channel, so a new loudness usually means a new channel
  identifier;
* three buttons at most; the reply occupies one place, so a notification with a reply shows two actions;
* the inline reply is delivered while the process of the application is alive, because its receiver is
  registered at run time. A notification that should survive a restart of the process offers an action with a
  payload instead;
* grouping draws the notifications together but the summary is the application's own notification with the same
  `GroupKey`: the package does not invent one.

The tap arrives at the activity, so forward it from `OnCreate` and `OnNewIntent` next to the one of the core:

```csharp
_rich = services.GetService(typeof(IRichNotificationService)) as AndroidRichNotificationService;
_notifications?.HandleIntent(Intent);   // activation: TakeActivation and Activated
_rich?.HandleIntent(Intent);            // the button of a rich notification: ActionInvoked
```

**Manual check on a device.** The steps in the order the feature was accepted:

1. Run the application on an Android 13 or later device and grant `POST_NOTIFICATIONS` on the screen that
   raises the notification.
2. Raise a notification with a `Person` and a `ReplyAction`: it appears as a conversation with the avatar, the
   name of the author and a reply field in the shade.
3. Open Settings → Apps → the application → Notifications: the channel is listed with its name, description and
   importance. Change the importance there and raise the notification again with the importance of the model:
   the setting does not go back down (`adb shell dumpsys notification --noredact` shows the channel).
4. Tap the body: the application opens and the payload arrives from `TakeActivation` after a cold start or from
   `Activated` while it runs.
5. Tap a button: `ActionInvoked` reports its identifier and both payloads.
6. Swipe the notification down, type into the reply field and send: `ReplyReceived` reports the text and the
   activity is not opened.
7. Raise a notification with `FullScreenIntent: true` and lock the screen. On Android 14 check the special
   access of the permission section first: without it the system shows a heads-up notification instead.
8. Raise a notification with `Progress` and update it with `OnlyAlertOnce: true`: the bar moves without a second
   sound. Raise one with `TimeoutAfter` and leave it alone: it disappears by itself.
9. `CancelAsync(id)` and `CancelAllAsync()` remove the notification; after `adb shell am force-stop` the
   notification is gone with the process, which is also where the reply stops arriving.

### What the application can do

A desktop build opens a link and cannot share; an Android phone shares and asks for a photo. `ICapabilityService`
declares that set once per build — the desktop implementation ships links, the clipboard and the file picker —
and `ApplicationRoot` publishes it, so a view asks the question it already has:

```xml
<Button Content="Share" keel:VisibleWhen.Capability="Share" .../>
```

A part that needs a feature nobody declared stays hidden, which is better than a button that does nothing. A
platform head replaces the service with its own set and the markup does not change.

### Sharing and a photo

A share hands text, a link or a file to another application; a photo comes back from the camera of the device.
The two ports carry no platform types, so the same screen runs on every head:

```csharp
public partial class NoteViewModel : ViewModel
{
    private readonly IShareService _share;
    private readonly IPhotoService _photo;

    public NoteViewModel(IShareService share, IPhotoService photo)
    {
        _share = share;
        _photo = photo;
    }

    [Command]
    private async Task ShareAsync(CancellationToken token)
    {
        var result = await _share.ShareAsync(
            new ShareRequest(
                Text: "Look at this note",
                Title: "A note",
                Link: new Uri("https://example.test/notes/42")),
            token);

        switch (result)
        {
            case ShareResult.Shared:
                break;
            case ShareResult.Cancelled:
                break;   // the user closed the sheet: nothing to report
            case ShareResult.Declined:
                // no target, no secure context or no user gesture: show the application's own fallback
                break;
        }
    }

    [Command]
    private async Task TakePhotoAsync(CancellationToken token)
    {
        var photo = await _photo.TakePhotoAsync(token);

        if (photo is null)
        {
            return;   // cancelled, refused or no camera: nothing to report
        }

        var bytes = photo.Bytes;
        var contentType = photo.ContentType;   // image/jpeg on Android, the type of the file on the web
    }
}
```

| Member | Meaning |
|---|---|
| `IShareService.IsSupported` | whether this head has a share action |
| `IShareService.ShareAsync` | shares; `Shared`, `Cancelled` or `Declined`, and a refusal never throws |
| `IPhotoService.IsSupported` | whether this head has a camera behind the port |
| `IPhotoService.TakePhotoAsync` | the picture with its content type, or `null` when cancelled or refused |
| `ShareRequest` | `Text`, `Title`, `Link`, `File`; the constructor needs at least one of text, link and file |
| `ShareFile` | `Name`, `ContentType`, `Bytes`; the platform copies the bytes, no folder is shared |
| `PhotoResult` | `Bytes` and `ContentType` |

A control appears exactly where the head declares the capability:

```xml
<Button Content="Share" keel:VisibleWhen.Capability="Share" .../>
<Button Content="Take a photo" keel:VisibleWhen.Capability="TakePhoto" .../>
```

| Head | `Share` | `TakePhoto` |
|---|:-:|:-:|
| Desktop (`AddKeelAvalonia`) | — | — |
| Android (`AddKeelAndroid`) | ✓ `ACTION_SEND` | ✓ `ACTION_IMAGE_CAPTURE` |
| iOS (`AddKeelIos`) | — | — |
| Web (`AddKeelWeb`) | ✓ `navigator.share` in a secure context | ✓ file input with `capture` |

The core registers `NoopShareService` and `NoopPhotoService`: `IsSupported` is `false`, a share answers
`ShareResult.Declined` and a capture answers `null`, so a desktop build and a head without a platform package
compile and run. `AddKeelAndroid` and `AddKeelWeb` replace them with their own ports; a registration of the
application, made before or after the call, wins.

**Android: the manifest.** A shared file and a captured photo are handed to another application, so the
application declares a `FileProvider`; the head writes the bytes into `<cache>/keel/` and builds the content URI
itself. The default authority is `{package}.keel.files`:

```xml
<manifest ...>
  <application ...>
    <provider
        android:name="androidx.core.content.FileProvider"
        android:authorities="${applicationId}.keel.files"
        android:exported="false"
        android:grantUriPermissions="true">
      <meta-data
          android:name="android.support.FILE_PROVIDER_PATHS"
          android:resource="@xml/file_paths" />
    </provider>
  </application>

  <!-- Android 11 and newer hide the camera from ResolveActivity without this query. -->
  <queries>
    <intent>
      <action android:name="android.media.action.IMAGE_CAPTURE" />
    </intent>
  </queries>

  <uses-feature android:name="android.hardware.camera.any" android:required="false" />
</manifest>
```

`FileProvider` itself comes from `Xamarin.AndroidX.Core`: add the package when the application does not
reference it already.

`Resources/xml/file_paths.xml`:

```xml
<?xml version="1.0" encoding="utf-8"?>
<paths>
  <cache-path name="keel" path="keel/" />
</paths>
```

The XML maps the cache folder the head uses; another folder means changing the provider, the XML and the
authority together. The camera answer arrives at the activity, so forward it next to the permission answer:

```csharp
protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
{
    base.OnActivityResult(requestCode, resultCode, data);

    _photo?.HandleResult(requestCode, resultCode, data);
}
```

`AndroidPhotoService.HandleResult` owns 0x4C00–0x4C3F, `AndroidPermissionService.HandleResult` owns
0x4B60–0x4BFF and the notification port owns 0x4B4C, so one result reaches exactly one service. A user pressing
back answers `null`, and `IsSupported` is `false` when the device has no camera or the manifest has no query.

**Checking on a device.**

1. Build and install the application: `dotnet build samples/AvaloniaMobile/AvaloniaMobile.csproj -c Release`.
2. Open the screen with the share button: it is visible on the phone, and the same markup hides it on the
   desktop.
3. Share text, a link and a file: the chooser opens and the target receives all three. Android reports
   `Shared` once the chooser is on screen, because it gives no reliable answer after it closes. On the web,
   closing the sheet answers `Cancelled`.
4. Take a photo: the camera opens and the screen receives the bytes. Press back: the call answers `null`.
5. Revoke the camera permission in the settings of the application: the capture is refused and answers `null`.

**Web.** `navigator.share` exists only in a secure context — HTTPS or `localhost` — and only with a transient
user activation, so `WebShareService.IsSupported` checks the context and the function, and `ShareAsync` answers
`Declined` when the gesture is gone. The photo is an `<input type="file" accept="image/*" capture>` created by
the page: a phone opens the camera, a desktop opens the file dialog, and `cancel` answers `null`.

## Background session

A phone sleeps a process that has no visible window, so a call, a sync or the upload of a queued message needs
to ask the platform to keep it alive. The contract is one sentence — "do not sleep while this work runs" — and
says nothing about the work, so the same screen runs on every head:

```csharp
public partial class UploadViewModel : ViewModel
{
    private readonly IBackgroundSession _session;

    public UploadViewModel(IBackgroundSession session)
    {
        _session = session;
        _session.Stopped += OnStopped;
    }

    [Command]
    private async Task UploadAsync(CancellationToken token)
    {
        if (!await _session.StartAsync(
              new BackgroundSessionRequest("upload", "Sending photos", "Tap to return"), token))
        {
            return;   // a refusal is not an error: finish in the foreground or ask again later
        }

        try
        {
            await _queue.FlushAsync(token);
        }
        finally
        {
            await _session.StopAsync(CancellationToken.None);
        }
    }

    private void OnStopped(object? sender, BackgroundSessionStoppedEventArgs e) => OnPropertyChanged(nameof(Notice));

    public override void OnDestroy()
    {
        _session.Stopped -= OnStopped;
        base.OnDestroy();
    }
}
```

| Member | Meaning |
|---|---|
| `IsSupported` | whether the platform can keep the process alive; `false` makes every call a no-op |
| `IsRunning` | whether a session is running now |
| `StartAsync` | asks for a session; `false` when the platform has no such notion or refused |
| `StopAsync` | ends the session; safe without a start |
| `Stopped` | raised when the platform ended a running session, with the reason |

One session at a time is enough for every platform Keel supports: a phone has a single permanent notification
of a foreground service. A second `StartAsync` while the session is running updates the request of the same
session and reports success; `StopAsync` without a start does nothing. `Stopped` is not raised for your own
`StopAsync` — the caller already knows — and it arrives on the UI thread: a report the platform makes on another
thread is marshalled through `IUiDispatcher`, so the handler may change the view model directly. A head with no
UI in the process — an Android service with no activity, say — keeps the thread of the platform with
`KeelOptions.RaisePortEventsOnUiThread = false`.

| Head | `IsSupported` | What happens |
|---|:-:|---|
| Desktop (`AddKeelAvalonia`) | `false` | `NoopBackgroundSession`: a visible window is not slept by the system |
| Web (`AddKeelWeb`) | `false` | the same no-op: a tab lives while it is open, and a service worker is outside Keel |
| Android (`AddKeelAndroid`) | `true` | a foreground service with a permanent low-importance notification |
| iOS | `false` | no implementation yet: the no-op stays, and a background task is a candidate for a later release |

The core registers `NoopBackgroundSession`; a head replaces it, like every other port. An application with a
platform of its own registers its own implementation: after `AddKeel*` it always wins, and on Android the
foreground session is one of the ports the head replaces because the service is built around the activity.

### Android: the manifest

The framework owns the service, but the **foreground service type belongs to the application**: a call, a sync
and a playback need different types, different permissions and different system limits. Declare the service and
the type of the work in `AndroidManifest.xml`:

```xml
<manifest xmlns:android="http://schemas.android.com/apk/res/android">
  <uses-permission android:name="android.permission.FOREGROUND_SERVICE" />
  <uses-permission android:name="android.permission.FOREGROUND_SERVICE_DATA_SYNC" />
  <uses-permission android:name="android.permission.POST_NOTIFICATIONS" />

  <application>
    <service
        android:name="Keel.Services.Background.KeelBackgroundService"
        android:exported="false"
        android:foregroundServiceType="dataSync" />
  </application>
</manifest>
```

The type is chosen once, so a session is one kind of work. By default the service outlives the task: it keeps
running when the user removes the application from the recents. Add `android:stopWithTask="true"` to end it with
the task, which the session reports as `Interrupted`. Common types:

| `foregroundServiceType` | Permission | For |
|---|---|---|
| `dataSync` | `FOREGROUND_SERVICE_DATA_SYNC` | an upload, a sync, a queue of messages |
| `mediaPlayback` | `FOREGROUND_SERVICE_MEDIA_PLAYBACK` | audio or video that keeps playing |
| `phoneCall` | `FOREGROUND_SERVICE_PHONE_CALL` | a call the system shows as a call |
| `microphone`, `camera` | `FOREGROUND_SERVICE_MICROPHONE`, `FOREGROUND_SERVICE_CAMERA` | recording that continues in the background |
| `location` | `FOREGROUND_SERVICE_LOCATION` | tracking with the location permission |
| `connectedDevice` | `FOREGROUND_SERVICE_CONNECTED_DEVICE` | a link to a watch, a car or another device |
| `shortService` | none | a minute of work that must finish quickly |
| `specialUse` | `FOREGROUND_SERVICE_SPECIAL_USE` | a case the list does not cover, with a declared subtype |

Android 14 and newer require the type and the permission of that type. A missing permission reaches the
application as `PermissionDenied`, a type the system does not accept as `SystemRestricted`, and neither is an
exception of the caller. The permanent notification is shown through the notification port: the framework asks
`POST_NOTIFICATIONS` once before the first start, and a refusal does not stop the service — Android keeps it
running with a notification the user may not see, so an application that needs the message checks the answer of
`RequestPermissionAsync` itself.

### Android: what the system refuses

The rules of a foreground service changed with every release and the answer may be "not now", which is not an
error of the application:

* **Android 12 and newer** forbid starting a foreground service from the background without an exemption.
  Start the session while the application is visible, or from a notification action, an exact alarm or another
  allowed case; `StartAsync` answers `false` with `SystemRestricted` otherwise.
* **Android 14 and newer** check the declared type and the permission of that type; a missing declaration ends
  in `PermissionDenied`.
* **Android 15 and newer** limit `dataSync` and `mediaProcessing` to six hours in twenty-four; the system ends
  the service and the session reports `ServiceLimit`.
* The system may end the service for its own reasons — memory pressure, an application update, a removed task —
  and the session reports `Interrupted`. A process killed outright reports nothing: the state lives in memory,
  and after a restart the application starts a new session when it resumes the work.

| `BackgroundSessionStopReason` | What the application does |
|---|---|
| `PermissionDenied` | ask the user for the notification or service permission, or finish in the foreground |
| `SystemRestricted` | wait until the application is visible and ask again; a "not now", not a failure |
| `ServiceLimit` | continue in a new session or finish in the foreground before the limit is reached |
| `Interrupted` | resume the work when the application starts again |
| `Unknown` | treat as `Interrupted`; `Message` carries the text of the platform for the log |

`StartAsync` returns `false` when the platform refuses to start; when the refusal happens at the call itself, the
same reason arrives through `Stopped` before the call returns. A failure after the start — a missing manifest
entry, a type the system does not accept — reaches `Stopped` a moment later, and `IsRunning` turns `false` then.
Neither path throws: a platform without background sessions answers `false` and does nothing at all.

### Checking the service on a device

The unit tests cover the state machine and the no-op; the foreground service itself is checked on a phone:

1. Declare the service with the type of the work (above), install the application and grant
   `POST_NOTIFICATIONS` when asked.
2. Start a session from a visible screen; the permanent notification appears and
   `adb shell dumpsys activity services Keel.Services.Background.KeelBackgroundService` shows the service in the
   foreground.
3. Press Home and leave the application for a few minutes; the work continues and the notification stays.
4. Stop the session; the notification goes away, `dumpsys` shows no service, and `Stopped` was not raised.
5. Revoke the notification permission in the system settings (`adb shell pm revoke <package>
   android.permission.POST_NOTIFICATIONS`), start again: the service still runs, so the application has to
   decide whether to continue without the visible notification.
6. Start a session from the background — for example, from `adb shell am start-foreground-service` before the
   application becomes visible — and check that `StartAsync` answers `false` and `Stopped` carries
   `SystemRestricted` instead of an exception.

## Connectivity

A request that failed is a late answer to "is there a network", and a socket that is still open is a wrong one:
the Wi-Fi is gone, the connection is not. `IConnectivityService` answers the question before the request and
tells when the answer changes:

```csharp
public partial class OfflineBarViewModel : ViewModel
{
    private readonly IConnectivityService _network;

    public OfflineBarViewModel(IConnectivityService network)
    {
        _network = network;
        _network.ConnectivityChanged += OnConnectivityChanged;
    }

    public bool IsVisible => _network.IsSupported && !_network.IsOnline;

    public override void OnDestroy()
    {
        _network.ConnectivityChanged -= OnConnectivityChanged;
        base.OnDestroy();
    }

    private void OnConnectivityChanged(object? sender, ConnectivityChangedEventArgs e) =>
      OnPropertyChanged(nameof(IsVisible));
}
```

| Member | Meaning |
|---|---|
| `IsSupported` | whether the platform has a notion of a network at all; `false` means the other two mean nothing |
| `IsOnline` | the state the platform reported last; a snapshot of the current state, not a request |
| `ConnectivityChanged` | raised after a real change, once per change; the arguments carry the new state |

What counts as online differs by platform, because the platforms measure different things:

| Platform | Online when |
|---|---|
| desktop | any interface is up with an address that is not the loopback one — `NetworkInterface.GetIsNetworkAvailable`, followed through `NetworkChange.NetworkAddressChanged` |
| Android | the default network is validated, that is `NET_CAPABILITY_VALIDATED` is set: a Wi-Fi behind a sign-in page is offline |
| web | `navigator.onLine` is true; the `online` and `offline` events of the page are the subscription |
| iOS | the desktop implementation: the platform reports the link, and the address event tells when it changed |

"Online" never means "the server is reachable": a captive portal, an API that is down and a request the system
blocked are all online. A screen that needs a particular host still checks the result of its request; the state
here is what tells it whether asking makes sense at all.

The event comes from the subscription of the platform — nothing is polled on a timer — and it arrives on the UI
thread: a callback the platform makes on another thread is marshalled through `IUiDispatcher`, so the handler
may change the view model directly. A head with no UI in the process keeps the thread of the platform with
`KeelOptions.RaisePortEventsOnUiThread = false`.

`AddKeelAvalonia` registers the desktop implementation, `AddKeelWeb` and `AddKeelAndroid` replace it with their
own; the interface, not the class, is what the heads have in common. The core alone registers
`NoopConnectivityService`: `IsSupported` is `false` and `IsOnline` stays `true`, so a screen that ignores the flag
does not block itself. An application with a better source of the truth — a health check of its own API, say —
registers its own `IConnectivityService`, before or after `AddKeel*`.

## Controls

| Control | What it does |
|---|---|
| `ApplicationRoot` | the root of an application: screen, overlays, system back, safe area |
| `BusyHost` | a progress indicator and an error panel above the content, driven by `BusyState` |
| `AsyncContent` | busy, error and empty in one control, driven by `BusyState` and `IsEmpty` |
| `PagedList` | a `PagedSource` list with load-more, empty, busy and error |
| `EmptyState` | an empty state with a title, a description and a command |
| `ResponsiveContent` | one of three bodies, chosen by width |
| `TypeContent` | a part by type |
| `KeyContent` | a part by key |
| `NavigationHost` | a nested stack, connected through the `Service` property |
| `BackRequestHandler` | the system back gesture through one chain |
| `OverlayHost` | the root above which overlays are shown |
| `NativeSurface` | a native view of the platform — video, a map — or ordinary content instead of it |

```xml
<views:ApplicationRoot Content="{Binding Current}" Backdrop="#66000000" />
```

`ApplicationRoot` is the only place where an application writes the markup of its root: an application on
`ConfigurableApplication` writes nothing else, and an application with a container of its own calls
`root.Attach(provider)` once and repeats it after the container changes — the control reconnects instead of
being recreated. `NativeSurface` shows `Surface` (usually the application's own `NativeControlHost`) and
`Content` when there is none: a phone plays video on a native surface, the desktop draws frames, and the markup
is the same.

```xml
<keel:BusyHost State="{Binding Loading}" RetryCommand="{Binding RefreshCommand}">
    <ListView ItemsSource="{Binding Items}" />
</keel:BusyHost>

<keel:EmptyState
    IsActive="{Binding IsEmpty}"
    Title="Nothing here yet"
    Description="The first order will appear here."
    Command="{Binding RefreshCommand}"
    CommandContent="Refresh" />
```

`BusyHost` shows the indicator while `IsBusy` and a panel with `Error` on failure; `RetryCommand` becomes a
retry button and the error template (`ErrorTemplate`) receives the `BusyState` itself. `EmptyState` has no
built-in texts or icons: everything comes from properties and a template.

### A form row

`Field` is one row of a form: the caption, the editor and the message the view model reports for that member.
The message comes from `INotifyDataErrorInfo` of the data context, which `ValidatableBase` already implements,
so the screen does not copy the error text into a `TextBlock` of its own.

```xml
<keel:Field Member="Number" Label="Number" Required="True">
    <TextBox Text="{Binding Number}"/>
</keel:Field>
```

`Required` marks the caption; the control does not reflect over the attributes of the member, because a trimmed
mobile build loses reflection first. The caption and the message carry the `keel-field-label` and
`keel-field-error` classes, so the look stays in the application styles. After a failed submit,
`Field.FocusFirstInvalid(form)` puts the keyboard into the first row with a message and scrolls it into view.

## Behaviors, triggers, converters

```xml
<!-- Visible from a bool, no converter -->
<TextBlock Text="offline" behaviors:VisibleWhen.Value="{Binding IsOffline}" />

<!-- Send on Enter and focus with the text selected -->
<TextBox behaviors:EnterKeyCommand.Command="{Binding SendCommand}"
         behaviors:FocusWhen.Value="{Binding IsComposerFocused}"
         behaviors:FocusWhen.SelectAll="True" />

<!-- A keyboard shortcut inside the element or the window -->
<Button behaviors:KeyGesture.Key="S"
        behaviors:KeyGesture.Modifiers="Control"
        behaviors:KeyGesture.Command="{Binding SaveCommand}"
        behaviors:KeyGesture.Scope="Window" />

<!-- A feed that sticks to the end but does not jump while the user reads above -->
<ScrollViewer behaviors:ScrollToEnd.Value="True"
              behaviors:ScrollToEnd.OnlyWhenAtBottom="True"
              behaviors:ScrollToEnd.Tolerance="48" />

<!-- The selected row is scrolled into the middle of the list -->
<ListBox behaviors:ScrollToItem.Value="{Binding SelectedItem}" />

<!-- Arrow buttons step through a horizontal strip; Avalonia names the element with #Strip -->
<Button behaviors:HorizontalScroll.Direction="Right"
        behaviors:HorizontalScroll.Target="{Binding ElementName=Strip}" />

<!-- The focus returns to the field on every new request -->
<TextBox behaviors:FocusTrigger.Value="{Binding FocusRequest}" />

<!-- Push to talk: work starts on press and ends on release -->
<Button behaviors:HoldCommand.Command="{Binding StartRecording}"
        behaviors:HoldCommand.ReleaseCommand="{Binding StopRecording}" />

<!-- A suggestions list closes on a press outside it -->
<Border behaviors:DismissOnClick.Command="{Binding CloseSuggestions}" />

<!-- Files from the clipboard go to the command on Ctrl+V (Cmd+V on macOS) while the zone has focus -->
<Border Focusable="True" behaviors:PasteFiles.Command="{Binding AddFilesCommand}" />

<!-- A screen reader names the control from the view model, once for the row, the input and the utterance -->
<Button behaviors:Accessible.Member="Number"
        behaviors:Accessible.Help="Opens the order"
        behaviors:Accessible.Required="True" />
```

| Group | What is there |
|---|---|
| Behaviors | `EventToCommand`, `DoubleClickCommand`, `LongPressCommand`, `EnterKeyCommand`, `DropFilesCommand`, `PasteFiles`, `HoldCommand`, `DismissOnClick`, `ScrollToItem`, `HorizontalScroll`, `FocusTrigger`, `KeyBinding`, `KeyGesture`, `Focus`, `FocusWhen` (+ `SelectAll`), `SelectAllOnFocus`, `ScrollToEnd`, `VisibleWhen`, `CollapsedWhen`, `Accessible` (+ `Name`, `Member`, `Help`, `Required`) |
| Triggers | `When`, `DataTrigger`, `MultiDataTrigger`, `PropertyTrigger`, `EventTrigger`, `ConditionalStyle` |
| Converters | `InverseBool`, `BoolToVisibility`, `NullToBool`, `NullToVisibility`, `StringEmptyToBool`, `EnumToBool`, `Compare`, `ByteSize`; in XAML as markup, `{conv:InverseBool}` |
| Control properties | `[StyledProperty]`, `[DirectProperty]`, `[AttachedProperty]` — all over a `partial` member; `Host` of the attached one selects the type it is attached to |

Every behavior releases its subscriptions when the element leaves the tree, builds them again when it returns
— a tab switch, a rebuilt template or a virtualized row — and starts no timers. Triggers are built on
bindings: no code is evaluated on every change. A name spelled wrong in `PropertyTrigger.Property`,
`KeyGesture.Key` or `KeyGesture.Modifiers` throws at the declaration instead of leaving an element that quietly
waits for something that never comes.

## Adaptive layout

One view, three shapes. `ResponsiveContent` picks a body from the width it is arranged into: compact below 600,
normal from 600 to 1024, wide from 1024.

```xml
<keel:ResponsiveContent>
    <keel:ResponsiveContent.CompactContent>
        <Grid> one column </Grid>
    </keel:ResponsiveContent.CompactContent>
    <keel:ResponsiveContent.WideContent>
        <Grid> rail, list and content </Grid>
    </keel:ResponsiveContent.WideContent>
</keel:ResponsiveContent>
```

A class without its own body falls back to the next narrower one, so two bodies cover three classes. The
thresholds live in one place, so every screen switches at the same width; the current class is exposed as
`SizeClass` for a style or a trigger. Bodies swap on a resize and on a phone rotation without any wiring.

The class does not have to be measured by every section of the screen. `ApplicationRoot` publishes it, with the
orientation, as inherited attached properties of `Adaptive`, so a style or a behavior below reads one value:

```xml
<StackPanel Spacing="8" keel:VisibleWhen.Class="Wide"> the rail next to the content </StackPanel>
```

A part marked with `VisibleWhen.Class` stays hidden while the host shows another class, so one markup keeps the
compact, the normal and the wide parts together instead of a wrapper per shape.

Two panes of one screen are `MasterDetail`: side by side from the normal class, the detail alone over the master
below it. `TryGoBack` reports that the detail covers the master — a system back request or an on-screen arrow
calls it and the view model clears its own selection, so a one-way bound detail is never overwritten.

```xml
<keel:MasterDetail Master="{Binding List}" Detail="{Binding SelectedItem}" MasterWidth="320"/>
```

## Threading

The framework polls nothing and blocks nothing. `SetProperty` raises on the calling thread, and so do the
`[DependsOn]` notifications. Avalonia does not guarantee that a scalar binding update reaches the dispatcher
on the UI thread, and collections must be changed there.

* `Debouncer` returns to the thread that scheduled it, so its action may touch bindings.
* `Throttler` runs its action immediately, on the calling thread.
* `IUiDispatcher` is the only seam to the UI thread: `IsOnUiThread`, `Post`, `InvokeAsync`.
* Long-running work belongs in `AsyncRelayCommand`, `BusyState.RunAsync` or an `async` method with `await`.
  Never `Task.Wait()` or `Task.Delay(...).Wait()`: they block a thread pool thread.
* `KeelRuntime.TimeProvider` — also `KeelOptions.TimeProvider` — is the clock of the waits and the timestamps
  the framework takes: `AsyncState.UpdatedAt`, the hold of `LongPressCommand`, the debouncer and the throttler.
  A test assigns a manual clock and drives them instead of sleeping. A `DispatcherTimer` stays where it is: it
  is the only timer that ticks on the UI thread, and the visual tree is written from the tick.
* `UiThreadGuard` names the bug instead of letting it crash later: turn `Enabled` on in a debug build and a
  change notification raised off the UI thread is reported once per member through `KeelRuntime.UnhandledError`
  — or through `Trace` when no receiver is installed. It never throws.

## Modules and view binding

### Modules

A module owns its screens, fragments, dialogs and services. It does not know the host: `Configure` receives a
builder and registers only the types of the module.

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

The generator writes `Keel.Generated.Orders.OrdersModuleExtensions.AddOrdersModule`, so the application has one
line:

```csharp
services.AddOrdersModule();              // generated entry point
// or, without the generated extension:
services.AddKeelModule<OrdersModule>();
```

`AddOrdersModule` registers the generated registration of the module and calls `Configure`. A second call is a
no-op, module dependencies listed in `DependsOn` are configured first, and a missing dependency, a cycle or two
modules with one name are startup errors. The module class itself is parameterless: services belong in
`builder.Services`, because `Configure` runs before the provider exists.

### Fluent builder and screen groups

The builder is fluent: every method returns the same builder. `Screen<T>`, `Fragment<T>`, `Dialog<T, TResult>` and
`Overlay<T, TResult>` register a type; `Screen("key")` and `Fragment("key")` register the pair declared with
`[View(..., Key = "key")]` or `Bind`. `Route` changes the route of the last screen, and `MapGroup` prefixes the
routes of its screens: `Screen<DashboardViewModel>("dashboard")` inside `MapGroup("admin", ...)` opens as
`admin/dashboard`.

### Navigation filters

A filter runs on the UI thread before the screen is created. It either calls `next` or leaves the current screen
and the stack unchanged:

```csharp
public sealed class RequireAdmin(ISession session) : IScreenFilter
{
    public Task InvokeAsync(ScreenContext context, ScreenNext next) =>
      session.IsAdmin ? next() : Task.CompletedTask;
}
```

`UseFilter<T>()` after `Screen<T>()` applies to that screen; without a preceding typed screen it applies to the
whole module.
A group filter applies to every route under the group prefix. Global filters run first, then group filters, then
the screen filter.

### Composed tables

An application may keep its own `Registration` and add any number of modules. The generated and module tables
for routes, dialogs, views and keyed views are composed instead of overwriting each other: the application
table is asked first, then module tables in reverse registration order. A route declared by two sources is a
startup error (`KEEL075`); dependency cycles, unknown dependencies, duplicate module names and invalid module
constructors use `KEEL070`–`KEEL074`.

### Keyed view pairs

A view pair can be named. `[View(typeof(BadgeView), Key = "badge")]` and
`Bind("badge", typeof(BadgeViewModel), typeof(BadgeView))` declare the same keyed pair:

```xml
<keel:KeyContent Key="badge" />
```

`KeyContent` stays a passive slot: a filled slot wins, a declared pair is created in the scope of the screen, and
an unused slot stays empty without an error. `KeyContent` never becomes a `ContentControl` and never creates a
keyed `DataTemplate`.

### BindByName

`BindByName<TViewModel>()` uses the generated `XViewModel -> XView` convention;
`BindByName<TViewModel, TView>()` names an explicit pair; `BindByName("App.ViewModels.HomeViewModel")` resolves
the pair by the generated name table. An explicit `Bind` or `BindByName<T, TView>` wins over `[View]`, and `[View]`
wins over the convention. Binding the same type twice without a replacement is an error. All tables are generated
`switch` statements, so the view path stays reflection-free and trim-safe.

## Dependency injection

`Microsoft.Extensions.DependencyInjection` is the composition root:

* `ConfigureServices(IServiceCollection)` in `ConfigurableApplication` takes your registrations; they run
  before the provider is built.
* **A registration of the application always wins, before or after `AddKeel*`.** A head replaces only the
  descriptors Keel registered itself; when the application registers a port more than once, the ordinary rule
  of the container applies and the last registration wins.
* The provider is built with `ValidateOnBuild`: a missing dependency fails at startup, not at the first
  navigation.
* `AppContainer` is a plain `IServiceProvider`; there is no container-specific API to learn.

| Service | Lifetime |
|---|---|
| `INavigationService` | singleton (the root stack) |
| `IWindowService`, `IDialogService`, `IOverlayService`, `IViewFactory`, `IUiDispatcher` | singleton |
| `IMediaBlobStore` (the file cache of media bytes) | singleton; the core and the web package register the no-op with `IsSupported` = `false` |
| `IAppStorage`, `ISettingsStore` | singleton |
| `IBackgroundSession` (the process stays alive while the work runs) | singleton |
| `IFragmentService` (also `ITypedFragments`, `IFragmentSlots`, `IFragmentStore`) | scoped, one per screen |
| `IMessengerService` | scoped, one per screen |
| `ViewModel` | scoped |
| `WindowViewModel` | singleton |
| `Fragment` | transient, created through a factory |

Three ports are the exception: a head replaces them even when the application registered its own
implementation, because the head is built around the same object and cannot work with a substitute:

| Port | Head that forces it | Why |
|---|---|---|
| `IPictureInPictureHost` | `AddKeelAndroid`, `AddKeelIos` | bound to the activity or to the player layer of the call |
| `INotificationService` | `AddKeelAndroid`, `AddKeelIos` | installs the delegate that receives the tap, and the permission service is built over that instance |
| `IBackgroundSession` | `AddKeelAndroid` | the foreground service owns the notification and the activity |

A registration the application makes **after** the call is still the last descriptor of the service type and
wins by the ordinary rule of the container; the head only replaces what it finds when it runs.

Every other port follows the rule above: `IDialogHost`, `IUiDispatcher`, `IWindowService`,
`IWindowPlacementStore`, `ICapabilityService`, `IPermissionService`, `IConnectivityService`, `ISecureStore`,
`IMediaBlobStore`, `IAppStorage`, `ISettingsStore`, `IShareService`, `IPhotoService` and `IWebStorage`. The
same policy is available to a head of a third party as
`KeelDefaults.ReplaceKeelDefault`/`ForceKeelDefault`; `IKeelDefault` marks the implementations Keel ships.

The screen types come from the registration the generator wrote at compile time — no reflection, so trimming
and NativeAOT see every view model:

```csharp
protected override IKeelRegistration? Registration => Keel.Generated.KeelRegistration.Instance;

// Plugins the compiler cannot see are scanned in addition
protected override Assembly[] PluginAssemblies => [typeof(FeatureModule).Assembly];
```

Without that line the assembly scan applies: the entry assembly plus the loaded assemblies that reference Keel.
`ForceLoadAssemblies()` is needed only when the models live in an assembly nothing has touched yet.

## Startup settings

Everything the application sets once lives in `KeelOptions`:

```csharp
protected override void ConfigureServices(IServiceCollection services)
{
    services.ConfigureKeel(options =>
    {
        options.ErrorText = exception => localizer["error", exception.Message];
        options.UnhandledError = exception => logger.LogError(exception, "background operation");
    });

    services.AddSingleton<IOrderRepository, OrderRepository>();
}
```

`AddKeel(options => ...)` and `AddKeelAvalonia(options => ...)` take the same delegate when the container is
built by hand. The settings are read without locks, so assign them before the first window.

`RaisePortEventsOnUiThread` is `true` unless set: the events of the ports — `ConnectivityChanged` and `Stopped`
— are marshalled to the UI thread, so a handler may change the view model directly. Set it to `false` for a head
that has no UI in the process and needs the thread of the platform, as an Android service does.

## Design-time data

```csharp
[DesignData(nameof(CreateDesign))]
public sealed partial class InboxViewModel : ViewModel
{
    public static InboxViewModel CreateDesign() => new() { Items = SampleItems() };
}
```

```xml
<views:InboxView
    d:DataContext="{x:Static vm:InboxViewModel.DesignInstance}" />
```

The generator adds `public static InboxViewModel DesignInstance`. The factory must be `static`, take no
parameters and return the type itself — anything else is a compile error. The instance is created once and
must not make network calls.

## Testing

A screen model is tested without a window system: the test doubles live in `src/Keel.Testing` (a project of
this repository, not a package) and are used through a project reference.

```csharp
using var provider = TestServices.Build(services => services.AddScoped<OrderViewModel>());
var dispatcher = provider.GetRequiredService<RecordingUiDispatcher>();

var screen = provider.CreateScope().ServiceProvider.GetRequiredService<OrderViewModel>();
await screen.LoadAsync(CancellationToken.None);

dispatcher.RunPending();   // runs what the model sent to the UI thread
```

`TestServices` builds a container with `ValidateOnBuild`, `RecordingUiDispatcher` queues work instead of
dispatching it, `DelegateDialogHost` answers a dialog without a window, `NavigationRecorder` records
navigations and `TestOverlayService` shows overlays without a host.

A view that forgets to unsubscribe is found the same way: hold a `WeakReference` where the last strong one is
dropped, then let `WeakReferenceAssert.AssertCollected` collect — a closed window that still keeps its view
model fails the test instead of leaking until the process ends.

## Trimming and NativeAOT

The core is marked as AOT compatible: `[Observable]`, `[Command]`, `[DependsOn]`, `[View]`, `[DesignData]` and
`[Accessible]`, `[Route]`, `[Dialog]` work at compile time, the validation plan of a form is generated as
delegates and attribute instances over its members, the route and dialog tables are `switch` over literals, the view table compares `Type` values, weak channel subscriptions fall back from `Expression.Compile` to
`MethodInfo.CreateDelegate` when dynamic code is unavailable. The generator writes a `DynamicDependency` for
every `[View]` type, so a trimmed build keeps the constructors the view factory creates views with. In the
working path, the only place where the framework reflects over types it did not create is the assembly scan in
`AddKeel`; a trimmed application uses the generated registration and keeps its models rooted.

Both assemblies are marked as trimming and AOT compatible, and the analyzers run on every build. The one
exception is `EventToCommand` and `EventTrigger`: the event is only known from XAML, so its name is resolved by
reflection and the lookup declares that requirement. Nothing is constructed at runtime — the forwarder is an
ordinary object — so both work in a trimmed and NativeAOT application; if a trimmed build dropped the event, the
subscription fails with a message naming the type and the event. The handler has to follow the `(sender, args)`
shape with arguments derived from `EventArgs`, which every Avalonia event does.

## Android and iOS

A mobile application is the same Keel application on another lifetime: view models, navigation, parts, overlays
and validation do not change, only the entry point and what a phone does not have.

### Entry

The phone starts `AndroidApp`/`iOSApp`, which starts Avalonia with the ordinary `ConfigurableApplication`:

```csharp
// AndroidApp.cs
[Application(Label = "Keel")]
public class AndroidApp : AvaloniaAndroidApplication<App>
{
    public AndroidApp(nint javaReference, JniHandleOwnership transfer)
        : base(javaReference, transfer) { }
}

// MainActivity.cs
[Activity(Label = "Keel", MainLauncher = true,
          Theme = "@android:style/Theme.Material.Light.NoActionBar",
          ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity
{
    public static MainActivity? Current { get; private set; }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        Current = this;                 // the container is built inside base.OnCreate
        base.OnCreate(savedInstanceState);

        if (Avalonia.Application.Current is App { AppContainer: { } services })
        {
            _notifications = services.GetService(typeof(INotificationService)) as AndroidNotificationService;
            _permissions = services.GetService(typeof(IPermissionService)) as AndroidPermissionService;
            _notifications?.HandleIntent(Intent);   // launched by a tap on a notification
        }
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        _notifications?.HandleIntent(intent);
    }

    public override void OnRequestPermissionsResult(int code, string[] permissions, Permission[] results)
    {
        base.OnRequestPermissionsResult(code, permissions, results);

        if (_permissions?.HandleResult(code, results) != true)
        {
            _notifications?.OnPermissionResult(results.Length > 0 && results[0] == Permission.Granted);
        }
    }
}
```

`App` differs from the desktop one only in the lifetime and the registration of the ports:

```csharp
public partial class App : Keel.Hosting.ConfigurableApplication
{
    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();
        this.UseKeelDataTemplates();

        if (ApplicationLifetime is ISingleViewApplicationLifetime single)
        {
            single.MainView = new MainView
            {
                DataContext = AppContainer!.GetRequiredService<MainViewModel>(),
            };
        }
    }

    protected override void ConfigureServices(IServiceCollection services)
    {
        services.AddKeelAndroid(MainActivity.Current!);          // on iOS: services.AddKeelIos()
        services.Replace(ServiceDescriptor.Singleton<IDialogHost, OverlayDialogHost>());
    }
}
```

`AddKeelAndroid` registers the platform ports — `IPictureInPictureHost`, `INotificationService`,
`IPermissionService`, `IBackgroundSession`, `IShareService` and `IPhotoService` — and swaps the desktop
capability set for `AndroidCapabilities`; `AddKeelIos(layer)` registers the ports and takes the player layer
for PiP. Three of them — the picture-in-picture host, the notifications and the background session — are
replaced even when the application registered its own, because the head is built around the activity and the
same notification instance; every other port follows the rule of the section above and a registration of the
application wins. Everything else comes from `AddKeelAvalonia`.

### Root

```xml
<UserControl xmlns:views="clr-namespace:Keel.Views;assembly=Keel.Avalonia">
    <views:ApplicationRoot Content="{Binding Current}" />
</UserControl>
```

The same control as in the desktop window. It takes the container through `IKeelApplication`, draws the
overlays, keeps the safe area and sends the system back gesture into `IBackRouter` — no code of your own.

### Dialogs, overlays, back

* dialogs — `OverlayDialogHost` (one registration, see above): `IDialogService` draws them as overlays;
* overlays — `IOverlayService` and `OverlayOptions` unchanged; the safe area is respected by default;
* back — the gesture and the system button go to `BackRequestHandler`: the top overlay closes first, then the
  nested stack, then the root one;
* PiP — `IPictureInPictureHost.TryEnter(viewModel)` when `IsSupported`;
* notifications — `INotificationService`, see the "Notifications" section;
* rich notifications — `IRichNotificationService` over `NotificationCompat`, see "Rich notifications on Android";
* permissions — `IPermissionService` for the camera, the microphone and notifications, see the "Permissions"
  subsection;
* share and photo — `IShareService` over `ACTION_SEND` and `IPhotoService` over `ACTION_IMAGE_CAPTURE`, see
  "Sharing and a photo";
* background work — `IBackgroundSession` over a foreground service; the manifest declares the service and its
  type, see the "Background session" section;
* network — `IConnectivityService` over `ConnectivityManager` with `NET_CAPABILITY_VALIDATED`, see the
  "Connectivity" section.

### What the application can do

The set is a property of the head, not of the view: `ICapabilityService` answers what this build can do and
`ApplicationRoot` publishes it to `keel:VisibleWhen.Capability`. A button whose feature nobody declared stays
hidden, so a head declares only what it really does:

| Head | `OpenLink` | `Share` | `Clipboard` | `Notifications` | `PickFiles` | `TakePhoto` |
|---|:-:|:-:|:-:|:-:|:-:|:-:|
| Desktop (`AddKeelAvalonia`) | ✓ | — | ✓ | — | ✓ | — |
| Android (`AddKeelAndroid`) | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |
| Web (`AddKeelWeb`) | ✓ | ✓ | ✓ | ✓ | ✓ | ✓ |

`AndroidCapabilities` derives from `MobileCapabilities` and takes every flag from the port registered in the
container — `INotificationService.IsSupported`, `IShareService.IsSupported` and `IPhotoService.IsSupported` — so
`VisibleWhen.Capability="Notifications"`, `"Share"` and `"TakePhoto"` cannot disagree with the phone. A device
without a camera, or a manifest without the camera query, declares no `TakePhoto` and the button stays hidden
instead of doing nothing. The iOS head keeps the desktop set for now — its notification port is there, the
declaration is not.

Permissions are a separate port: `IPermissionService` asks for the camera, the microphone and notifications at
runtime, and the manifest entries with the forwarding of `OnRequestPermissionsResult` are described in the
"Permissions" subsection.

### What a phone does not have

| On the desktop | On a phone |
|---|---|
| `IWindowService` | `IsSupported` = `false`, the call throws `NotSupportedException`; an overlay replaces the window |
| `TrayIcon`, `WindowState`, window titles | none |
| `EnterKeyCommand`, `KeyGesture`, `PasteFiles` | meaningless without a keyboard; for touch there are `LongPressCommand` and `HoldCommand` |
| `NativeSurface` with `Surface` | on the contrary, it is needed here: video uses a native surface |

### Settings and network

`JsonWindowPlacementStore` and file settings in general work: on Android and iOS they land in the folder of the
application. For system settings (`NSUserDefaults`, `Preferences`) register a service of your own — the
framework does not replace them. A session token and a key belong to `ISecureStore`: the Keystore on Android and
the Keychain on iOS — see "Secrets" in "Storage and settings".

Android 9 and newer forbid plain HTTP: for a local server add `android:usesCleartextTraffic="true"` to the
manifest or a `network_security_config`. The same applies to gRPC over h2c.

## Web

A web application is the same Keel application on the browser lifetime: view models, navigation, parts, overlays
and validation do not change; the entry point, the root and the ports do.

### Entry

The head is a `Microsoft.NET.Sdk.WebAssembly` project targeting `net10.0-browser`:

```csharp
internal static class Program
{
    private static Task Main(string[] args) => AppBuilder.Configure<App>()
      .WithInterFont()
      .StartBrowserAppAsync("out");
}
```

`App` is the usual `ConfigurableApplication`; only the registration of the ports and the lifetime differ:

```csharp
public partial class App : Keel.Hosting.ConfigurableApplication
{
    public override void OnFrameworkInitializationCompleted()
    {
        base.OnFrameworkInitializationCompleted();
        this.UseKeelDataTemplates();

        // Подписка на стек живёт в конструкторе, поэтому корень создаётся до первой навигации.
        var root = AppContainer!.GetRequiredService<WebRootViewModel>();
        AppContainer!.GetRequiredService<INavigationService>().NavigateTo<ShellViewModel>();

        if (ApplicationLifetime is ISingleViewApplicationLifetime single)
        {
            single.MainView = new MainView { DataContext = root };
        }
    }

    protected override IReadOnlyList<Type> RegisterServices(IServiceCollection services) =>
      services.AddKeelWeb(Registration!, PluginAssemblies);
}
```

`AddKeelWeb` is `AddKeelAvalonia` plus the ports of a page:

* `IDialogHost` — `OverlayDialogHost`, because a page has no windows;
* `ICapabilityService` — `OpenLink`, `Clipboard`, `PickFiles` and `Notifications`, plus `Share` and `TakePhoto`
  when the browser has them;
* `INotificationService` — `WebNotificationService` over the notification API of the browser;
* `IShareService` — `WebShareService` over `navigator.share`, see "Sharing and a photo";
* `IPhotoService` — `WebPhotoService` over `<input type="file" accept="image/*" capture>`, see the same section;
* `IPermissionService` — `WebPermissionService`: notifications through the Permissions API of the page, the
  camera and the microphone `NotSupported`, see the "Permissions" subsection;
* `IWindowPlacementStore` — `WebWindowPlacementStore` over `localStorage`;
* `IBackRouter` — `WebBackRouter`, the same chain connected to the back button of the tab;
* `IWebStorage` — `localStorage` as a key-value store for the application;
* `IMediaBlobStore` — `NoopMediaBlobStore`: the port is in the container, `IsSupported` is `false` and a write
  answers `false`, so a page downloads the bytes again instead of keeping them.

### Root

The same `ApplicationRoot` as on the desktop and on a phone: the screen, the overlays, the system back and the
safe area. The single view is one line:

```xml
<views:ApplicationRoot Content="{Binding Current}" />
```

### What a page has and has not

| On the desktop | In a page |
|---|---|
| `IWindowService` | `IsSupported` = `false`, the call throws `NotSupportedException`; an overlay replaces the window |
| a notification of a closed application | the notification lives while the tab is open; a tap brings the tab back |
| a folder for settings | `IWebStorage` and `IWindowPlacementStore` use `localStorage` |
| the system back gesture | the back button of the tab walks the same chain: the top overlay, the nested stack, the root stack |
| a file system | no; a picked file comes from the file dialog of the browser |
| a share action | `navigator.share` only in a secure context and with a user gesture; otherwise `Share` is undeclared |
| a camera | `<input type="file" accept="image/*" capture>`: the camera on a phone, the file dialog on a desktop |
| a disk cache of media bytes | `IsSupported` = `false` and a write answers `false`: the application downloads again |
| a background session | `IsSupported` = `false`: a tab lives while it is open, and a service worker is outside Keel |

The module of the bridge is compiled into the package and imported as a `data:` URL, so the head needs no file
next to `index.html` and the build does not hash it. A page whose content policy forbids `data:` in `script-src`
registers its own bridge instead.

### Settings and network

`localStorage` survives a reload of the tab and dies with the browser profile. A secret is kept by
`ISecureStore`: WebCrypto encrypts it and the non-extractable key lives in IndexedDB, so a copy of `localStorage`
alone opens nothing — see "Secrets" in "Storage and settings". A page served over HTTPS cannot call a plain HTTP
service: mixed content is blocked, so the API is either HTTPS or same-origin. gRPC over h2c needs a TLS
terminator in front.

The network of the page is `IConnectivityService` over `navigator.onLine` and its `online` and `offline` events:
the browser reports that it has a network stack, not that the server answers — see the "Connectivity" section.

## Samples and building

* `samples/AvaloniaApp` — the demo application: a rail of fourteen sections, light and dark themes and a
  Russian/English switch, one screen per feature — capabilities, forms with `Field`, a paged feed with
  `LatestOperation`, commands, the message channel, master and detail with parts, overlays, dialogs and windows,
  notifications, the adaptive layout and a gallery of snippets with line numbers and colours that follow the
  theme. The switch above the theme button changes the language of the whole demo: the markup reads its texts
  from the resources and follows at once, and the open section is opened again so the lines its view model
  composed are built in the same language. Every section is a `[Route]`, so `AvaloniaApp --smoke=feed` opens it
  directly and `--smoke` opens the first one.
* `samples/AvaloniaMobile` — an Android head on the same controls: `ApplicationRoot`, a dialog as an
  overlay, a notification and PiP. It is not part of the solution, so the desktop build needs no Android SDK.
* `samples/AvaloniaWeb` — the same gallery as a WebAssembly head: it compiles the screens and models of the
  desktop demo from their files, so a change reaches both, and adds a section of its own — the ports of the page.
  `dotnet run --project samples/AvaloniaWeb` serves it, and `?smoke=web` opens the web section directly.

```bash
dotnet build
dotnet test tests/Keel.Tests/Keel.Tests.csproj                        # core, any OS
dotnet test tests/Keel.Avalonia.Tests/Keel.Avalonia.Tests.csproj      # headless Avalonia, any OS
dotnet test tests/Keel.Generators.Tests/Keel.Generators.Tests.csproj  # core generators
dotnet test tests/Keel.Avalonia.Generators.Tests/Keel.Avalonia.Generators.Tests.csproj
```

The mobile head is built on its own — it needs the `android` workload and an Android SDK with the platform the
workload expects (`ANDROID_HOME`):

```bash
dotnet build samples/AvaloniaMobile/AvaloniaMobile.csproj -c Release
# the package lands in bin/Release/net10.0-android/com.example.keelmobile-Signed.apk
```

The rich notification package is compiled for Android only, so it is built on its own as well, like the mobile
head: it is not part of the solution to keep the desktop build free of the Android SDK, and `scripts/pack.sh`
packs and verifies it together with the family. Its XML documentation is enforced by the compiler.

The web project builds and packs without `wasm-tools`; the workload is only needed for a publish with native/AOT
assets. A regular publish:

```bash
dotnet publish samples/AvaloniaWeb/AvaloniaWeb.csproj -c Release
# the application lands in bin/Release/net10.0-browser/publish/wwwroot
```

## License

MIT — see [LICENSE](LICENSE).
