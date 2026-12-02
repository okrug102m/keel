using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services.Windows;

/// <summary>
/// <see cref="IWindowService"/> for Avalonia: a window around the view of the view model, modal or not, with
/// the title, size and placement from <see cref="WindowOptions"/>.
/// </summary>
/// <remarks>
/// The working area comes from <c>Screens</c> of the owner window, never from a guess about the operating
/// system; the coordinates are converted from pixels with the scaling of that screen.
/// </remarks>
public sealed class WindowService : IWindowService, IKeelDefault
{
    private readonly IServiceProvider _services;
    private readonly IViewFactory _views;
    private readonly IWindowPlacementStore _placements;
    private readonly IUiDispatcher _dispatcher;
    private readonly bool? _supported;
    private readonly List<OpenWindow> _open = [];
    private readonly object _gate = new();

    /// <summary>
    /// Creates the service over the container that owns the windows, the factory that draws them, the store
    /// of sizes and positions and the dispatcher that puts the UI work where it belongs.
    /// </summary>
    public WindowService(
      IServiceProvider services,
      IViewFactory views,
      IWindowPlacementStore placements,
      IUiDispatcher dispatcher)
      : this(services, views, placements, dispatcher, supported: null)
    {
    }

    /// <summary>
    /// Same as the public constructor with an explicit answer for <see cref="IsSupported"/>: a host without a
    /// desktop lifetime — a test — can still exercise the window path.
    /// </summary>
    internal WindowService(
      IServiceProvider services,
      IViewFactory views,
      IWindowPlacementStore placements,
      IUiDispatcher dispatcher,
      bool? supported)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(views);
        ArgumentNullException.ThrowIfNull(placements);
        ArgumentNullException.ThrowIfNull(dispatcher);

        _services = services;
        _views = views;
        _placements = placements;
        _dispatcher = dispatcher;
        _supported = supported;
    }

    /// <inheritdoc />
    public bool IsSupported =>
      _supported ?? Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime;

    /// <inheritdoc />
    public IReadOnlyList<object> OpenWindows
    {
        get
        {
            lock (_gate)
            {
                return _open.Select(entry => entry.ViewModel).ToArray();
            }
        }
    }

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

        OpenWindow? entry;

        lock (_gate)
        {
            entry = _open.FirstOrDefault(candidate => ReferenceEquals(candidate.ViewModel, viewModel));
        }

        if (entry is null)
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

        // With a single view there is nowhere to show a window: a failure inside Avalonia explains nothing, so this
        // is an explicit error naming what to use instead of a window.
        if (!IsSupported)
        {
            throw new NotSupportedException(
              "This application has no separate windows: show the view model with IOverlayService, and register " +
              "OverlayDialogHost as IDialogHost so dialogs use the same host.");
        }

        options ??= new WindowOptions();

        if (TryFindOpen(options.Id, out var existing))
        {
            await _dispatcher.InvokeAsync(() => Activate(existing.Window)).ConfigureAwait(true);
            await existing.Closed.Task.ConfigureAwait(true);

            return existing;
        }

        // A window view model is owned by the container: its hooks already run with the application.
        var lifetime = viewModel is IWindowViewModel ? null : new ObjectLifetime(viewModel, provider);

        if (lifetime is not null)
        {
            await lifetime.CreatedAsync().ConfigureAwait(true);
        }

        // A window is a UI object and the caller may be on another thread: the window is built and added to the
        // open list where it lives.
        var entry = await _dispatcher.InvokeAsync(() =>
        {
            var content = _views.Create(viewModel) as Control ?? new FallbackView(viewModel.GetType());
            var window = new WindowView(content);
            var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var result = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
            var opened = new OpenWindow(options.Id, viewModel, window, closed, result);

            window.Closed += (_, _) =>
            {
                closed.TrySetResult();
                result.TrySetResult(null);
                DialogResultCompletion.Complete(viewModel);
            };
            Apply(window, viewModel, options, options.Modal ? MainWindow : null);

            lock (_gate)
            {
                _open.Add(opened);
            }

            return opened;
        }).ConfigureAwait(true);

        using var registration = cancellationToken.Register(() => WindowCloser.Close(entry.Window));
        CloseWhenResultIsSet(viewModel, entry.Window, entry.Closed.Task);

        try
        {
            await _dispatcher.InvokeAsync(() =>
            {
                var owner = options.Modal ? MainWindow : null;

                if (owner is not null)
                {
                    return entry.Window.ShowDialog(owner);
                }

                entry.Window.Show();
                return entry.Closed.Task;
            }).ConfigureAwait(true);
        }
        finally
        {
            try
            {
                await _dispatcher.InvokeAsync(() =>
                {
                    lock (_gate)
                    {
                        _open.Remove(entry);
                    }

                    Remember(entry.Window, options);
                }).ConfigureAwait(true);
            }
            finally
            {
                // The destroy hook runs where the window lived, and the token is cancelled after it returns.
                if (lifetime is not null)
                {
                    await _dispatcher.InvokeAsync(() => lifetime.DestroyAndReleaseAsync()).ConfigureAwait(true);
                }
            }
        }

        return entry;
    }

    private static Window? MainWindow =>
      (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

    private static void CloseWhenResultIsSet(object viewModel, Window window, Task closed)
    {
        if (viewModel is not IDialogResultSource source)
        {
            return;
        }

        _ = closeAsync(source.Result, window, closed);

        static async Task closeAsync(Task result, Window window, Task closed)
        {
            // Whichever comes first: a set result closes the window, and a window the user closed ends the wait
            // instead of keeping the window and its view model alive until the process ends.
            if (await Task.WhenAny(result, closed).ConfigureAwait(true) == result)
            {
                WindowCloser.Close(window);
            }
        }
    }

    private bool TryFindOpen(string? id, out OpenWindow entry)
    {
        entry = null!;

        if (string.IsNullOrEmpty(id))
        {
            return false;
        }

        OpenWindow? found;

        lock (_gate)
        {
            found = _open.FirstOrDefault(candidate => string.Equals(candidate.Id, id, StringComparison.Ordinal));
        }

        if (found is null)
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

    private void Apply(Window window, object viewModel, WindowOptions options, Window? owner)
    {
        window.Title = options.Title ?? (viewModel as IWindowTitle)?.Title ?? string.Empty;
        window.CanResize = options.Resizable;
        window.MinWidth = options.MinWidth ?? 0;
        window.MinHeight = options.MinHeight ?? 0;

        if (options.SizeToContent)
        {
            // Size to content: Width and Height become a cap instead of a fixed size.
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

        if (state is null)
        {
            window.WindowStartupLocation = options.Placement == WindowPlacement.CenterOwner && owner is not null
              ? WindowStartupLocation.CenterOwner
              : WindowStartupLocation.CenterScreen;

            return;
        }

        window.WindowStartupLocation = WindowStartupLocation.Manual;

        // The saved point decides which monitor the window belongs to, and that monitor decides the scale:
        // a dialog the user moved to a screen with another DPI comes back there instead of on the owner.
        var screen = ScreenFor(owner, state) ?? Screen(owner);
        var scale = ScaleOf(screen, owner);

        SetPosition(window, state.Left, state.Top, scale);

        if (!options.SizeToContent)
        {
            window.Width = state.Width;
            window.Height = state.Height;
        }

        Clamp(window, screen, scale);
    }

    /// <summary>
    /// Finds the monitor the saved state belongs to: the coordinates are logical, so each screen is tried
    /// with its own scale, and the one that contains the resulting point wins.
    /// </summary>
    private static Screen? ScreenFor(Window? owner, WindowPlacementState state)
    {
        var screens = owner?.Screens;

        if (screens is null)
        {
            return null;
        }

        foreach (var screen in screens.All)
        {
            var scale = screen.Scaling > 0 ? screen.Scaling : 1;
            var point = new PixelPoint((int)Math.Round(state.Left * scale), (int)Math.Round(state.Top * scale));

            if (screen.Bounds.Contains(point) || screen.WorkingArea.Contains(point))
            {
                return screen;
            }
        }

        return null;
    }

    private static double ScaleOf(Screen? screen, Window? owner)
    {
        var chosen = screen ?? Screen(owner);

        return chosen is { Scaling: > 0 } ? chosen.Scaling : 1;
    }

    private static double Scaling(Window? owner)
    {
        var screen = Screen(owner);

        return screen is { Scaling: > 0 } ? screen.Scaling : 1;
    }

    private static Screen? Screen(Window? owner)
    {
        var screens = owner?.Screens;

        if (screens is null)
        {
            return null;
        }

        return (owner is not null ? screens.ScreenFromWindow(owner) : null) ?? screens.Primary;
    }

    private static void SetPosition(Window window, double left, double top, double scale)
    {
        window.Position = new PixelPoint(
          (int)Math.Round(left * scale),
          (int)Math.Round(top * scale));
    }

    private static void Clamp(Window window, Screen? screen, double scale)
    {
        if (screen is null)
        {
            return;
        }

        // WorkingArea comes in physical pixels, window coordinates are logical.
        var left = screen.WorkingArea.X / scale;
        var top = screen.WorkingArea.Y / scale;
        var right = left + (screen.WorkingArea.Width / scale);
        var bottom = top + (screen.WorkingArea.Height / scale);

        if (!double.IsNaN(window.Width))
        {
            if (window.Width > right - left)
            {
                window.Width = right - left;
            }

            left = Math.Max(left, right - window.Width);
        }

        if (!double.IsNaN(window.Height))
        {
            if (window.Height > bottom - top)
            {
                window.Height = bottom - top;
            }

            top = Math.Max(top, bottom - window.Height);
        }

        window.Position = new PixelPoint(
          (int)Math.Round(Math.Max(screen.WorkingArea.X / scale, Math.Min(window.Position.X / scale, left)) * scale),
          (int)Math.Round(Math.Max(screen.WorkingArea.Y / scale, Math.Min(window.Position.Y / scale, top)) * scale));
    }

    private void Remember(Window window, WindowOptions options)
    {
        if (!options.RememberPlacement || string.IsNullOrEmpty(options.Id))
        {
            return;
        }

        // The position of the window is physical, its screen owns the scale that turns it into the logical
        // values the store keeps: the main window may sit on a monitor with another DPI.
        var scale = Scaling(window);

        _placements.Save(
          options.Id,
          new WindowPlacementState
          {
              Left = window.Position.X / scale,
              Top = window.Position.Y / scale,
              Width = window.Width,
              Height = window.Height,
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
