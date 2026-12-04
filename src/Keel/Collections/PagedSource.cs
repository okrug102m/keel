using System.Collections;
using System.ComponentModel;

namespace Keel.Collections;

/// <summary>
/// List that fills itself a page at a time: <c>LoadMoreAsync</c> asks for the next page, a short page
/// ends the source and <c>RefreshAsync</c> starts over, so a feed does not keep a copy of the loading
/// routine in its view model.
/// </summary>
/// <remarks>
/// <para>
/// The loader receives the offset, the size of the page and the token of the call, which is everything a remote
/// source needs. It does not have to return disjoint pages: a row an earlier page already brought is dropped by
/// value, so an inclusive range of a server does not double the last row. That guarantee is why every loaded value
/// is also kept in a set, which costs O(n) memory beyond <see cref="Items"/>; a loader that returns unique rows
/// still pays that cost, and should use a plain collection if the extra memory matters.
/// </para>
/// <para>
/// The rows are composed, not inherited: <c>Items</c> is the collection a view binds to, and the loading
/// state lives next to it. The collection is meant for the thread that owns the UI — the one that also reads it;
/// two calls at once do not start two requests, the second returns <c>false</c> until the first has finished.
/// </para>
/// </remarks>
public sealed class PagedSource<T> : INotifyPropertyChanged, IPagedSource
{
    private readonly Func<int, int, CancellationToken, Task<IReadOnlyList<T>>> _loader;
    private readonly HashSet<T> _loaded = new();
    private readonly object _loadGate = new();
    private Task _loadTail = Task.CompletedTask;
    private bool _hasMore = true;
    private bool _hasLoaded;
    private bool _isLoading;
    private int _generation;

    /// <summary>Creates the collection over a page loader.</summary>
    /// <param name="loader">Loads a page: the offset of the first row, the size of the page, the token.</param>
    /// <param name="pageSize">Rows asked for at a time.</param>
    public PagedSource(Func<int, int, CancellationToken, Task<IReadOnlyList<T>>> loader, int pageSize = 20)
    {
        ArgumentNullException.ThrowIfNull(loader);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        _loader = loader;
        PageSize = pageSize;
    }

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Rows loaded so far: what a view binds to.</summary>
    public ObservableRangeCollection<T> Items { get; } = new();

    IEnumerable IPagedSource.Items => Items;

    /// <summary>Rows asked for at a time.</summary>
    public int PageSize { get; }

    /// <summary>Whether the source may have another page; <c>false</c> after a page shorter than the size.</summary>
    public bool HasMore
    {
        get => _hasMore;
        private set => Set(ref _hasMore, value, nameof(HasMore));
    }

    /// <summary>Whether at least one page has arrived, including an empty first page.</summary>
    public bool HasLoaded
    {
        get => _hasLoaded;
        private set => Set(ref _hasLoaded, value, nameof(HasLoaded));
    }

    /// <summary>Whether a page is being loaded right now.</summary>
    public bool IsLoading
    {
        get => _isLoading;
        private set => Set(ref _isLoading, value, nameof(IsLoading));
    }

    /// <summary>Asks for the next page and adds the rows that are new.</summary>
    /// <param name="cancellationToken">Cancels the call; the rows of a cancelled page are not added.</param>
    /// <returns><c>true</c> when the page added at least one row.</returns>
    public Task<bool> LoadMoreAsync(CancellationToken cancellationToken = default)
    {
        if (_isLoading || !_hasMore)
        {
            return Task.FromResult(false);
        }

        return LoadPageAsync(Volatile.Read(ref _generation), cancellationToken);
    }

    /// <summary>Empties the collection and loads the first page again.</summary>
    /// <param name="cancellationToken">Cancels the call; the rows of a cancelled page are not added.</param>
    /// <returns><c>true</c> when the first page added at least one row.</returns>
    /// <remarks>
    /// A page that was already in flight belongs to the old generation and is discarded when it completes:
    /// refresh never lets stale rows reappear in the cleared collection.
    /// </remarks>
    public Task<bool> RefreshAsync(CancellationToken cancellationToken = default)
    {
        var generation = Interlocked.Increment(ref _generation);

        Items.Clear();
        _loaded.Clear();
        HasMore = true;
        HasLoaded = false;
        IsLoading = false;

        return LoadPageAsync(generation, cancellationToken);
    }

    private async Task<bool> LoadPageAsync(int generation, CancellationToken cancellationToken)
    {
        IsLoading = true;

        try
        {
            // A refresh may start while the previous page is still in the loader. The loader itself is not
            // re-entrant: the new generation waits here, then the stale page is dropped below.
            var page = await LoadSerializedAsync(
              () => _loader(Items.Count, PageSize, cancellationToken),
              cancellationToken).ConfigureAwait(true);

            // A refresh or a newer load owns the collection now; this page must not touch it.
            if (generation != Volatile.Read(ref _generation))
            {
                return false;
            }

            HasLoaded = true;

            List<T>? fresh = null;

            for (var index = 0; index < page.Count; index++)
            {
                var item = page[index];

                if (_loaded.Add(item))
                {
                    fresh?.Add(item);
                }
                else if (fresh is null)
                {
                    // A duplicate is rare: until it appears the page itself is the range to add, so no
                    // second list is allocated for the common case.
                    fresh = new List<T>(page.Count);

                    for (var previous = 0; previous < index; previous++)
                    {
                        fresh.Add(page[previous]);
                    }
                }
            }

            if (fresh is null)
            {
                if (page.Count > 0)
                {
                    Items.AddRange(page);
                }

                HasMore = page.Count >= PageSize;

                return page.Count > 0;
            }

            if (fresh.Count > 0)
            {
                Items.AddRange(fresh);
            }

            HasMore = page.Count >= PageSize;

            return fresh.Count > 0;
        }
        finally
        {
            if (generation == Volatile.Read(ref _generation))
            {
                IsLoading = false;
            }
        }
    }

    private async Task<IReadOnlyList<T>> LoadSerializedAsync(
      Func<Task<IReadOnlyList<T>>> load,
      CancellationToken cancellationToken)
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task previous;

        lock (_loadGate)
        {
            previous = _loadTail;
            _loadTail = release.Task;
        }

        try
        {
            await previous.WaitAsync(cancellationToken).ConfigureAwait(true);

            return await load().ConfigureAwait(true);
        }
        finally
        {
            release.TrySetResult();
        }
    }

    private void Set(ref bool storage, bool value, string name)
    {
        if (storage == value)
        {
            return;
        }

        storage = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
