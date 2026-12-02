using Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services.Overlays;

/// <summary>
/// <see cref="IOverlayService"/> for Avalonia: draws the overlay in the <see cref="OverlayHost"/> and completes
/// when it is closed.
/// </summary>
/// <remarks>
/// Nothing here knows where the overlay sits on the screen: the host is a panel in a window or in the single
/// view of a mobile application, and the placement only chooses the box inside it. A call to
/// <see cref="Update"/> keeps the view and its <c>DataContext</c>, so a full-screen layer becomes a corner
/// picture-in-picture without losing its state.
/// </remarks>
public sealed class OverlayService : IOverlayService
{
    private readonly IServiceProvider _services;
    private readonly IViewFactory _views;
    private readonly IUiDispatcher _dispatcher;

    // Open layers in stack order, bottom to top: CloseTop, Escape and the hosts all read this one list.
    private readonly List<Entry> _entries = [];
    private readonly object _gate = new();

    // The stack of hosts: the top one draws the overlay, and a host that left the tree receives nothing.
    private readonly List<OverlayHost> _hosts = [];

    private OverlayHost? Host => _hosts.Count == 0 ? null : _hosts[^1];

    /// <summary>
    /// Creates the service over the container that owns the scopes, the factory that draws the views and the
    /// dispatcher that puts the UI work where it belongs.
    /// </summary>
    public OverlayService(IServiceProvider services, IViewFactory views, IUiDispatcher dispatcher)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(views);
        ArgumentNullException.ThrowIfNull(dispatcher);

        _services = services;
        _views = views;
        _dispatcher = dispatcher;
    }

    /// <inheritdoc />
    public bool IsOpen
    {
        get
        {
            lock (_gate)
            {
                return _entries.Count > 0;
            }
        }
    }

    /// <summary>
    /// Connects the host that draws the overlays; the host calls it when it joins the visual tree. A host that
    /// joins later becomes the one that draws, and the one before it is used again when it leaves.
    /// </summary>
    /// <param name="host">Panel that will draw the overlays.</param>
    public void Attach(OverlayHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        _hosts.Remove(host);
        _hosts.Add(host);
    }

    /// <summary>
    /// Takes the host back when it leaves the visual tree, so it never draws an overlay opened after that.
    /// The overlays it was drawing are closed: a caller waiting for one must not wait for a window that is
    /// gone, and the entry must not keep the view model alive.
    /// </summary>
    /// <param name="host">Panel that was passed to <see cref="Attach"/>.</param>
    public void Detach(OverlayHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        _hosts.Remove(host);

        Entry[] drawn;

        lock (_gate)
        {
            drawn = _entries.Where(candidate => ReferenceEquals(candidate.Host, host)).ToArray();
        }

        foreach (var entry in drawn)
        {
            entry.Result.TrySetResult(null);
        }
    }

    void IOverlayService.AttachHost(IOverlayHost host)
    {
        if (host is OverlayHost overlayHost)
        {
            Attach(overlayHost);
        }
    }

    void IOverlayService.DetachHost(IOverlayHost host)
    {
        if (host is OverlayHost overlayHost)
        {
            Detach(overlayHost);
        }
    }

    [Obsolete("Use AttachHost(IOverlayHost); this overload is removed in v6.")]
    void IOverlayService.AttachHost(object? host)
    {
        if (host is OverlayHost overlayHost)
        {
            Attach(overlayHost);
        }
    }

    [Obsolete("Use DetachHost(IOverlayHost); this overload is removed in v6.")]
    void IOverlayService.DetachHost(object? host)
    {
        if (host is OverlayHost overlayHost)
        {
            Detach(overlayHost);
        }
    }

    /// <summary>
    /// Closes the layer on top of <paramref name="host"/> that may be dismissed with Escape; the layer comes
    /// from the same stack as <see cref="CloseTop"/>, so the key and the system back button agree.
    /// </summary>
    /// <param name="host">Host that received the key.</param>
    /// <returns><c>true</c> when a layer was closed.</returns>
    public bool TryCloseTopOnEscape(IOverlayHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        Entry? entry;

        lock (_gate)
        {
            entry = _entries.FindLast(candidate =>
              ReferenceEquals(candidate.Host, host) && candidate.Options.CloseOnEscape);
        }

        entry?.Result.TrySetResult(null);

        return entry is not null;
    }

    /// <inheritdoc />
    public async Task<TResult?> ShowAsync<TViewModel, TResult>(
      OverlayOptions? options = null,
      CancellationToken cancellationToken = default)
      where TViewModel : class
    {
        using var scope = _services.GetRequiredService<IServiceScopeFactory>().CreateScope();
        var viewModel = scope.ServiceProvider.GetRequiredService<TViewModel>();
        var lifetime = new ObjectLifetime(viewModel, scope.ServiceProvider);

        try
        {
            await lifetime.CreatedAsync().ConfigureAwait(true);

            return await ShowCoreAsync<TViewModel, TResult>(viewModel, options, cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            await lifetime.DestroyAndReleaseAsync().ConfigureAwait(true);
        }
    }

    /// <inheritdoc />
    public Task<TResult?> ShowAsync<TViewModel, TResult>(
      TViewModel viewModel,
      OverlayOptions? options = null,
      CancellationToken cancellationToken = default)
      where TViewModel : class
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        return ShowCoreAsync<TViewModel, TResult>(viewModel, options, cancellationToken);
    }

    /// <inheritdoc />
    public void Close(object viewModel, object? result = null)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        Entry? entry;

        lock (_gate)
        {
            entry = _entries.Find(candidate => ReferenceEquals(candidate.ViewModel, viewModel));
        }

        entry?.Result.TrySetResult(result);
    }

    /// <inheritdoc />
    public void CloseTop()
    {
        Entry? entry;

        lock (_gate)
        {
            // The stack is kept in layer order, so the last entry is the one drawn on top.
            entry = _entries.Count > 0 ? _entries[^1] : null;
        }

        entry?.Result.TrySetResult(null);
    }

    /// <inheritdoc />
    public bool Update(object viewModel, OverlayOptions options)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(options);

        // The host arranges a child and marks the layout dirty, so the call belongs to the UI thread.
        return _dispatcher.Send(() =>
        {
            Entry? entry;

            lock (_gate)
            {
                entry = _entries.Find(candidate => ReferenceEquals(candidate.ViewModel, viewModel));
            }

            // A host that left the tree no longer draws the overlay: there is nothing to update.
            if (entry is null || !_hosts.Contains(entry.Host))
            {
                return false;
            }

            var wasTopMost = entry.Options.TopMost;
            entry.Options = options;

            if (!entry.Host.Update(entry.Container, options))
            {
                return false;
            }

            // A new TopMost changes the place of the layer in the stack: the host drew it there, the service
            // closes it from the same place.
            lock (_gate)
            {
                OverlayStack.Place(_entries, entry, candidate => candidate.Options.TopMost, wasTopMost);
            }

            return true;
        });
    }

    private async Task<TResult?> ShowCoreAsync<TViewModel, TResult>(
      TViewModel viewModel,
      OverlayOptions? options,
      CancellationToken cancellationToken)
      where TViewModel : class
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Order: explicit call arguments, then the options from [Overlay] on the model itself, then the defaults.
        options ??= (viewModel as IOverlayOptionsSource)?.Options ?? new OverlayOptions();

        var result = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);

        // The host, the view and the children of the host are UI objects, and the caller may be on any thread:
        // the whole opening runs where they live.
        var entry = await _dispatcher.InvokeAsync(() =>
        {
            var host = Host ?? throw new InvalidOperationException(
              "No OverlayHost is attached: put a Keel.Views.OverlayHost into the root of the window or of the single view.");

            var content = _views.Create(viewModel) as Control ?? new FallbackView(viewModel.GetType());
            var opened = new Entry(viewModel, content, host, options, result);

            lock (_gate)
            {
                // The stack keeps the drawn order: a TopMost layer stays above the layers opened after it, and
                // CloseTop, Escape and the drawing all read this one list.
                OverlayStack.Add(_entries, opened, candidate => candidate.Options.TopMost);
            }

            try
            {
                host.Show(content, options, () => result.TrySetResult(null));
            }
            catch
            {
                lock (_gate)
                {
                    _entries.Remove(opened);
                }

                throw;
            }

            return opened;
        }).ConfigureAwait(true);

        using var registration = cancellationToken.Register(() => result.TrySetResult(null));
        CloseWhenResultIsSet(viewModel, result);

        try
        {
            return await result.Task.ConfigureAwait(true) is TResult value ? value : default;
        }
        finally
        {
            lock (_gate)
            {
                _entries.Remove(entry);
            }

            DialogResultCompletion.Complete(viewModel);

            // The continuation may run on any thread, and removing the view touches the tree.
            await _dispatcher.InvokeAsync(() => entry.Host.Hide(entry.Container)).ConfigureAwait(true);
        }
    }

    private static void CloseWhenResultIsSet(object viewModel, TaskCompletionSource<object?> result)
    {
        if (viewModel is not IDialogResultSource source)
        {
            return;
        }

        _ = closeOnResultAsync(source.Result, result);

        static async Task closeOnResultAsync(Task source, TaskCompletionSource<object?> result)
        {
            if (await Task.WhenAny(source, result.Task).ConfigureAwait(true) == source)
            {
                result.TrySetResult(null);
            }
        }
    }

    /// <summary>
    /// One open overlay: the view model, the view, the host that draws it, the parameters it was opened with
    /// and the result the caller waits for.
    /// </summary>
    private sealed class Entry
    {
        public Entry(
          object viewModel,
          Control container,
          OverlayHost host,
          OverlayOptions options,
          TaskCompletionSource<object?> result)
        {
            ViewModel = viewModel;
            Container = container;
            Host = host;
            Options = options;
            Result = result;
        }

        public object ViewModel { get; }

        public Control Container { get; }

        public OverlayHost Host { get; }

        public OverlayOptions Options { get; set; }

        public TaskCompletionSource<object?> Result { get; }
    }
}
