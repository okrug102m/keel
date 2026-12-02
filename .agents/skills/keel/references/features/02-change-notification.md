# Change notification

**Use when** replacing a hand-written `INotifyPropertyChanged`, a backing field, or a manual
`PropertyChanged?.Invoke`.

**README:** `#change-notification`, `#everyday-tasks-without-keel-and-with-keel`.

## Replace

```csharp
// before: field + setter + PropertyChanged
// after:
public partial class FeaturesViewModel : ViewModel
{
    [Observable]
    [Notifies(nameof(IsPositive))]
    [Notifies(nameof(SaveCommand))]
    public partial int Count { get; set; }

    public bool IsPositive => Count > 0;

    partial void OnCountChanged(int value) { /* after the value is written */ }
}
```

- `[Observable]` supports a partial property and a private field with an initializer (`[Observable] private int _count = 5;`
  generates `Count`). A partial property cannot have an initializer — that is `KEEL021` and names the field form.
- `[Notifies(nameof(X))]` re-raises `X`: a property gets `PropertyChanged`, a generated command gets
  `CanExecuteChanged`. An unknown name is `KEEL033`, a compile error.
- `[DependsOn(...)]` declares the edge on the dependent member once: works for properties and commands, subscribes
  to a nested `INotifyPropertyChanged` source and to a collection's `CollectionChanged`, and allows cycles (each
  member is raised once per change). A plain field as a source is `KEEL034`.
- `ObservableRangeCollection<T>` is followed one level into the items; `Batch()` collapses item changes into one
  notification.
- A `ManagedObject` (screen, fragment, dialog) releases nested subscriptions in `OnDestroy`; a bare `BindableBase`
  holds the owner weakly. Subscriptions start at the first `PropertyChanged` subscriber.
- `ManagedObject.Messenger` is available inside a managed object (new in 5.3.0).

**Platforms:** everywhere; generators run at compile time, no reflection, trimming-safe.

**Sample:** `samples/AvaloniaApp/ViewModels/HomeViewModel.cs`, `CounterViewModel.cs`, `FeedViewModel.cs`.

**Traps:** `PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(X)))` is now dead code next to the
generated property; `[Observable]` on a partial property with `= value` does not compile; a dependent member that
is a plain field never updates; a manual `OnPropertyChanged(nameof(Source))` reaches `[DependsOn]` as well.

**Verify:** build (generator diagnostics are errors) and a view model test asserting `PropertyChanged` for the
source and the dependent member.
