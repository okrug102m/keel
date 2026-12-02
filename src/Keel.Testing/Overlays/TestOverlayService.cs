


namespace Keel.Testing.Overlays;

/// <summary>
/// Overlay service without a visual host: it records what was shown and answers <see cref="Close"/> and
/// <see cref="CloseTop"/>, so a test drives an overlay the way the user would.
/// </summary>
/// <remarks>
/// The service keeps the options each overlay was opened with, so a test checks the placement as well as the
/// content, and <see cref="Update"/> reports exactly what the view layer would have applied.
/// </remarks>
public sealed class TestOverlayService : IOverlayService
{
    private readonly List<Entry> _entries = [];
    private readonly Func<Type, object>? _create;

    /// <summary>
    /// Creates the service.
    /// </summary>
    /// <param name="create">
    /// Builds a view model of the requested type for the overload that does not take one; <c>null</c> makes
    /// that overload throw, which is what a test that never uses it wants.
    /// </param>
    public TestOverlayService(Func<Type, object>? create = null)
    {
        _create = create;
    }

    /// <summary>
    /// Raised after an overlay is shown, with its view model.
    /// </summary>
    public event Action<object>? Opened;

    /// <inheritdoc />
    public bool IsOpen => _entries.Count > 0;

    /// <summary>
    /// View models of the overlays that are open right now, bottom to top.
    /// </summary>
    public IReadOnlyList<object> Shown => [.. _entries.Select(entry => (object)entry.ViewModel)];

    /// <summary>
    /// Options of the overlay on top, or <c>null</c> when nothing is open.
    /// </summary>
    public OverlayOptions? LastOptions => _entries.Count == 0 ? null : _entries[^1].Options;

    /// <inheritdoc />
    public Task<TResult?> ShowAsync<TViewModel, TResult>(
      OverlayOptions? options = null,
      CancellationToken cancellationToken = default)
      where TViewModel : class
    {
        var create = _create ?? throw new InvalidOperationException(
          "The overload that resolves a view model needs a factory: pass one to the constructor of TestOverlayService.");

        return ShowAsync<TViewModel, TResult>((TViewModel)create(typeof(TViewModel)), options, cancellationToken);
    }

    /// <inheritdoc />
    public Task<TResult?> ShowAsync<TViewModel, TResult>(
      TViewModel viewModel,
      OverlayOptions? options = null,
      CancellationToken cancellationToken = default)
      where TViewModel : class
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        var entry = new Entry(viewModel, options ?? new OverlayOptions());

        // The double keeps the same order as the real stack, so a test sees the layer the user sees on top.
        OverlayStack.Add(_entries, entry, candidate => candidate.Options.TopMost);

        Opened?.Invoke(viewModel);

        return WaitAsync<TResult>(entry, cancellationToken);
    }

    /// <inheritdoc />
    public void Close(object viewModel, object? result = null)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        var entry = _entries.Find(candidate => ReferenceEquals(candidate.ViewModel, viewModel));

        if (entry is null)
        {
            return;
        }

        _entries.Remove(entry);
        entry.Result.TrySetResult(result);
    }

    /// <inheritdoc />
    public void CloseTop()
    {
        if (_entries.Count > 0)
        {
            Close(_entries[^1].ViewModel);
        }
    }

    /// <inheritdoc />
    public bool TryCloseTopOnEscape(IOverlayHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        return false;
    }

    /// <inheritdoc />
    public void AttachHost(IOverlayHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
    }

    /// <inheritdoc />
    public void DetachHost(IOverlayHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
    }

    /// <inheritdoc />
    public bool Update(object viewModel, OverlayOptions options)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(options);

        var entry = _entries.Find(candidate => ReferenceEquals(candidate.ViewModel, viewModel));

        if (entry is null)
        {
            return false;
        }

        var wasTopMost = entry.Options.TopMost;
        entry.Options = options;
        OverlayStack.Place(_entries, entry, candidate => candidate.Options.TopMost, wasTopMost);

        return true;
    }

    private async Task<TResult?> WaitAsync<TResult>(Entry entry, CancellationToken cancellationToken)
    {
        using var registration = cancellationToken.Register(() =>
        {
            // Cancellation closes the overlay the same way the real service does.
            if (_entries.Remove(entry))
            {
                entry.Result.TrySetResult(null);
            }
        });

        return await entry.Result.Task.ConfigureAwait(false) is TResult value ? value : default;
    }

    /// <summary>
    /// One open overlay: its view model, the options it was opened with and the result the caller waits for.
    /// </summary>
    private sealed class Entry
    {
        public Entry(object viewModel, OverlayOptions options)
        {
            ViewModel = viewModel;
            Options = options;
        }

        public object ViewModel { get; }

        public OverlayOptions Options { get; set; }

        public TaskCompletionSource<object?> Result { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
