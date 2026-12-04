# Collections

**Use when** replacing `ObservableCollection` plumbing, adding a paged feed, refreshing a list without losing
selection, or bulk-updating rows.

**README:** `#collections`.

## Replace

```csharp
public ObservableRangeCollection<string> Items { get; } = [];
Items.AddRange(["alpha", "beta", "gamma"]);         // one Reset, not one event per item
Items.ReplaceAll(next);                              // one Reset
Items.RemoveAll(predicate);                          // one Reset
Items.ApplySort(comparison);                         // one Reset

Items.SyncBy(loaded, item => item.Id, (existing, incoming) => existing.CopyFrom(incoming));

var feed = new PagedSource<Message>((offset, count, token) => api.MessagesAsync(offset, count, token));
await feed.LoadMoreAsync();                          // Items, HasMore, RefreshAsync
```

- `SyncBy` reuses instances by key: selection and scroll survive, and only changed rows get `Add`/`Remove`/`Move`.
- `PagedSource<T>` owns paging: `Items`, `HasMore` (false after a short page), `RefreshAsync` (empties and loads
  page one); two concurrent calls do not start two requests, and a stale refresh is discarded.
- `PagedList` (Avalonia) binds that source and carries the list: first page on attach, next page near the end,
  `ItemTemplate`, `SelectedItem`, and the empty/busy/error states. Use it instead of an `ItemsControl` plus a
  scroll handler; `Source`, `AutoLoad`, `LoadMoreThreshold`, `IsLoading`, `HasMore`, `IsEmpty`.
- `ObservableDictionary<TKey,TValue>` keeps its comparer and raises `INotifyCollectionChanged`; it backs keyed
  fragment slots.
- `[DependsOn(nameof(Items))]` follows `CollectionChanged`, not `Count`/`Item[]`, so one operation is one
  notification. Item-level changes are followed one level deep and can be collapsed with `Batch()`.

**Platforms:** everywhere. Change a bound collection only on the UI thread.

**Sample:** `samples/AvaloniaApp/ViewModels/FeedViewModel.cs`, `Views/FeedView.axaml`.

**Traps:** adding items one by one in a loop where `AddRange` exists; re-creating the collection on refresh (loses
selection and subscriptions); calling `RefreshAsync` from `PagedSource` in parallel with `LoadMoreAsync` and
expecting a queue; replacing the instance that a `[DependsOn]` subscription followed.

**Verify:** a test asserting one `CollectionChanged` for `AddRange`/`ReplaceAll` and that `SyncBy` keeps the same
instance for an unchanged key.
