using System.Windows;
using Keel.Abstractions;
using Keel.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services;

/// <summary>
/// <see cref="IWindowService"/> for WPF: a window around the view of the view model, modal or not, with the
/// title, size and placement from <see cref="WindowOptions"/>.
/// </summary>
/// <remarks>
/// The working area comes from <see cref="SystemParameters.WorkArea"/>: the framework never guesses where a
/// screen is, and a saved position is clamped into that area instead of being restored verbatim.
/// </remarks>
public sealed class WindowService : IWindowService
{
    private readonly IServiceProvider _services;
    private readonly IViewFactory _views;
    private readonly IWindowPlacementStore _placements;
    private readonly List<OpenWindow> _open = [];

    /// <summary>
    /// Creates the service over the container that owns the windows, the factory that draws them and the store
    /// of sizes and positions.
    /// </summary>
    public WindowService(IServiceProvider services, IViewFactory views, IWindowPlacementStore placements)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(views);
        ArgumentNullException.ThrowIfNull(placements);

        _services = services;
        _views = views;
        _placements = placements;
    }

    /// <inheritdoc />
    public IReadOnlyList<object> OpenWindows => _open.Select(entry => entry.ViewModel).ToArray();

    /// <inheritdoc />
    public Task ShowAsync<TViewModel>(bool modal, CancellationToken cancellationToken = default)
      where TViewModel : class
    {
        return ShowAsync<TViewModel>(new WindowOptions { Modal = modal }, cancellationToken);
    }

    /// <inheritdoc />
    public Task ShowAsync<TViewModel>(WindowOptions? options = null, CancellationToken cancellationToken = default)
      where TViewModel : class
    {
        return ShowResolvedAsync<TViewModel>(options, cancellationToken);
    }

    /// <inheritdoc />
    public Task ShowAsync(object viewModel, WindowOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        // The view model was created outside the container, so the window owns its lifecycle hooks.
        return ShowCoreAsync(viewModel, options, provider: null, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<TResult?> ShowDialogAsync<TResult>(
      object viewModel,
      WindowOptions? options = null,
      CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        if (viewModel is not IDialogResultSource<TResult> typed)
        {
            throw new ArgumentException(
              $"'{viewModel.GetType()}' does not expose a result of type '{typeof(TResult)}'.",
              nameof(viewModel));
        }

        var entry = await ShowCoreAsync(viewModel, options, provider: null, cancellationToken).ConfigureAwait(true);

        // A result set by the dialog wins; a window closed by its own button leaves it empty.
        return typed.Result.IsCompletedSuccessfully ? typed.Result.Result : Default<TResult>(entry);
    }

    /// <inheritdoc />
    public bool Close(object viewModel, object? result = null)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        var entry = _open.FirstOrDefault(candidate => ReferenceEquals(candidate.ViewModel, viewModel));

        if (entry == null)
        {
            return false;
        }

        entry.Result.TrySetResult(result);
        WindowCloser.Close(entry.Window);

        return true;
    }

    private static TResult? Default<TResult>(OpenWindow entry)
    {
        return entry.Result.Task.IsCompletedSuccessfully && entry.Result.Task.Result is TResult result ? result : default;
    }

    private async Task ShowResolvedAsync<TViewModel>(WindowOptions? options, CancellationToken cancellationToken)
      where TViewModel : class
    {
        using var scope = _services.GetRequiredService<IServiceScopeFactory>().CreateScope();
        var viewModel = scope.ServiceProvider.GetRequiredService<TViewModel>();

        await ShowCoreAsync(viewModel, options, scope.ServiceProvider, cancellationToken).ConfigureAwait(true);
    }

    private async Task<OpenWindow> ShowCoreAsync(
      object viewModel,
      WindowOptions? options,
      IServiceProvider? provider,
      CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        options ??= new WindowOptions();

        if (TryFindOpen(options.Id, out var existing))
        {
            Activate(existing.Window);
            await existing.Closed.Task.ConfigureAwait(true);

            return existing;
        }

        // A window view model is owned by the container: its hooks already run with the application.
        var managed = viewModel is IWindowViewModel ? null : viewModel as IInternalManagedObject;

        if (managed is IServiceProviderHost host && provider != null)
        {
            host.AttachServices(provider);
        }

        managed?.OnCreated();

        var content = _views.Create(viewModel) as FrameworkElement ?? new FallbackView(viewModel.GetType());
        var window = new WindowView(content);
        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var result = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var entry = new OpenWindow(options.Id, viewModel, window, closed, result);

        _open.Add(entry);
        window.Closed += (_, _) => closed.TrySetResult();

        using var registration = cancellationToken.Register(() => WindowCloser.Close(window));
        CloseWhenResultIsSet(viewModel, window);

        Apply(window, viewModel, options);

        try
        {
            if (options.Modal && MainWindow is { } owner)
            {
                window.Owner = owner;
                window.ShowDialog();
            }
            else
            {
                window.Show();
            }

            await closed.Task.ConfigureAwait(true);
        }
        finally
        {
            _open.Remove(entry);
            Remember(window, options);
            managed?.OnDestroy();
        }

        return entry;
    }

    private static Window? MainWindow => Application.Current?.MainWindow;

    private static void CloseWhenResultIsSet(object viewModel, Window window)
    {
        if (viewModel is not IDialogResultSource source)
        {
            return;
        }

        _ = closeAsync(source.Result, window);

        static async Task closeAsync(Task result, Window window)
        {
            await result.ConfigureAwait(true);
            WindowCloser.Close(window);
        }
    }

    private bool TryFindOpen(string? id, out OpenWindow entry)
    {
        entry = null!;

        if (string.IsNullOrEmpty(id))
        {
            return false;
        }

        var found = _open.FirstOrDefault(candidate => string.Equals(candidate.Id, id, StringComparison.Ordinal));

        if (found == null)
        {
            return false;
        }

        entry = found;
        return true;
    }

    private static void Activate(Window window)
    {
        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        window.Activate();
    }

    private void Apply(Window window, object viewModel, WindowOptions options)
    {
        window.Title = options.Title ?? (viewModel as IWindowTitle)?.Title ?? string.Empty;
        window.ResizeMode = options.Resizable ? ResizeMode.CanResize : ResizeMode.NoResize;
        window.MinWidth = options.MinWidth ?? 0;
        window.MinHeight = options.MinHeight ?? 0;

        if (options.SizeToContent)
        {
            // Размер по содержимому: Width и Height становятся потолком, а не фиксацией.
            window.SizeToContent = SizeToContent.WidthAndHeight;

            if (options.Width is { } maxWidth)
            {
                window.MaxWidth = maxWidth;
            }

            if (options.Height is { } maxHeight)
            {
                window.MaxHeight = maxHeight;
            }
        }
        else
        {
            window.SizeToContent = SizeToContent.Manual;

            if (options.Width is { } width)
            {
                window.Width = width;
            }

            if (options.Height is { } height)
            {
                window.Height = height;
            }
        }

        var state = options.RememberPlacement ? _placements.TryGet(options.Id ?? string.Empty) : null;

        if (state == null)
        {
            // CenterOwner without an owner would fall back to a corner, so a modeless window takes the middle
            // of the screen instead.
            window.WindowStartupLocation = options.Placement == WindowPlacement.CenterScreen || !options.Modal
              ? WindowStartupLocation.CenterScreen
              : WindowStartupLocation.CenterOwner;

            return;
        }

        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = state.Left;
        window.Top = state.Top;

        if (!options.SizeToContent)
        {
            window.Width = state.Width;
            window.Height = state.Height;
        }

        Clamp(window);
    }

    private static void Clamp(Window window)
    {
        var area = SystemParameters.WorkArea;

        if (window.Width > area.Width)
        {
            window.Width = area.Width;
        }

        if (window.Height > area.Height)
        {
            window.Height = area.Height;
        }

        window.Left = Math.Clamp(window.Left, area.Left, Math.Max(area.Left, area.Right - window.Width));
        window.Top = Math.Clamp(window.Top, area.Top, Math.Max(area.Top, area.Bottom - window.Height));
    }

    private void Remember(Window window, WindowOptions options)
    {
        if (!options.RememberPlacement || string.IsNullOrEmpty(options.Id))
        {
            return;
        }

        var bounds = window.RestoreBounds;
        var empty = bounds.IsEmpty;

        _placements.Save(
          options.Id,
          new WindowPlacementState
          {
              Left = empty ? window.Left : bounds.Left,
              Top = empty ? window.Top : bounds.Top,
              Width = empty ? window.ActualWidth : bounds.Width,
              Height = empty ? window.ActualHeight : bounds.Height,
          });
    }

    /// <summary>
    /// One open window: the view model, the window itself and the two tasks the callers wait for.
    /// </summary>
    private sealed record OpenWindow(
      string? Id,
      object ViewModel,
      Window Window,
      TaskCompletionSource Closed,
      TaskCompletionSource<object?> Result);
}
