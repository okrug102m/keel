using Avalonia.Controls;
using Keel.Abstractions;
using Keel.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services;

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
    private readonly List<Entry> _entries = [];
    // The stack of hosts: the top one draws the overlay, and a host that left the tree receives nothing.
    private readonly List<OverlayHost> _hosts = [];

    private OverlayHost? Host => _hosts.Count == 0 ? null : _hosts[^1];

    /// <summary>
    /// Creates the service over the container that owns the scopes and the factory that draws the views.
    /// </summary>
    public OverlayService(IServiceProvider services, IViewFactory views)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(views);

        _services = services;
        _views = views;
    }

    /// <inheritdoc />
    public bool IsOpen => _entries.Count > 0;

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

        foreach (var entry in _entries.Where(candidate => ReferenceEquals(candidate.Host, host)).ToArray())
        {
            entry.Result.TrySetResult(null);
        }
    }

    /// <summary>
    /// Typed form of <see cref="IOverlayService.AttachHost"/>: the host is this platform's control, so the
    /// cast stays here and not in the host, which must not know the implementation.
    /// </summary>
    void IOverlayService.AttachHost(object? host)
    {
        if (host is OverlayHost overlayHost)
        {
            Attach(overlayHost);
        }
    }

    /// <summary>
    /// Typed form of <see cref="IOverlayService.DetachHost"/>.
    /// </summary>
    void IOverlayService.DetachHost(object? host)
    {
        if (host is OverlayHost overlayHost)
        {
            Detach(overlayHost);
        }
    }

    /// <inheritdoc />
    public async Task<TResult?> ShowAsync<TViewModel, TResult>(
      OverlayOptions? options = null,
      CancellationToken cancellationToken = default)
      where TViewModel : class
    {
        using var scope = _services.GetRequiredService<IServiceScopeFactory>().CreateScope();
        var viewModel = scope.ServiceProvider.GetRequiredService<TViewModel>();

        return await ShowCoreAsync<TViewModel, TResult>(viewModel, options, cancellationToken).ConfigureAwait(true);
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

        _entries
          .Find(candidate => ReferenceEquals(candidate.ViewModel, viewModel))?
          .Result.TrySetResult(result);
    }

    /// <inheritdoc />
    public void CloseTop()
    {
        if (_entries.Count > 0)
        {
            _entries[^1].Result.TrySetResult(null);
        }
    }

    /// <inheritdoc />
    public bool Update(object viewModel, OverlayOptions options)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(options);

        var entry = _entries.Find(candidate => ReferenceEquals(candidate.ViewModel, viewModel));

        // A host that left the tree no longer draws the overlay: there is nothing to update.
        if (entry is null || !_hosts.Contains(entry.Host))
        {
            return false;
        }

        entry.Options = options;

        return entry.Host.Update(entry.Container, options);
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

        var host = Host ?? throw new InvalidOperationException(
          "No OverlayHost is attached: put a Keel.Views.OverlayHost into the root of the window or of the single view.");

        var content = _views.Create(viewModel) as Control ?? new FallbackView(viewModel.GetType());
        var result = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var entry = new Entry(viewModel, content, host, options, result);

        _entries.Add(entry);
        host.Show(content, options, () => result.TrySetResult(null));

        using var registration = cancellationToken.Register(() => result.TrySetResult(null));
        CloseWhenResultIsSet(viewModel, result);

        try
        {
            return await result.Task.ConfigureAwait(true) is TResult value ? value : default;
        }
        finally
        {
            _entries.Remove(entry);
            host.Hide(content);
        }
    }

    private static void CloseWhenResultIsSet(object viewModel, TaskCompletionSource<object?> result)
    {
        if (viewModel is not IDialogResultSource source)
        {
            return;
        }

        _ = closeOnResultAsync(source.Result, result);

        static async Task closeOnResultAsync(Task task, TaskCompletionSource<object?> result)
        {
            await task.ConfigureAwait(true);
            result.TrySetResult(null);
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
