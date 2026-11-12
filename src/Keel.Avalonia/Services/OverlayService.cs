using Avalonia.Controls;
using Avalonia.Media;
using Keel.Abstractions;
using Keel.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services;

/// <summary>
/// <see cref="IOverlayService"/> for Avalonia: draws the overlay in the <see cref="OverlayHost"/> of the main
/// window and completes when it is closed.
/// </summary>
/// <remarks>
/// Nothing here knows where the overlay sits on the screen: the host is a panel in the window, and the
/// placement only chooses the alignment of the content inside it.
/// </remarks>
public sealed class OverlayService : IOverlayService
{
    private readonly IServiceProvider _services;
    private readonly IViewFactory _views;
    private readonly List<Entry> _entries = [];
    private OverlayHost? _host;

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
    /// Connects the host of the window; the host calls it when it joins the visual tree.
    /// </summary>
    /// <param name="host">Panel that will draw the overlays.</param>
    public void Attach(OverlayHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        _host = host;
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

    private async Task<TResult?> ShowCoreAsync<TViewModel, TResult>(
      TViewModel viewModel,
      OverlayOptions? options,
      CancellationToken cancellationToken)
      where TViewModel : class
    {
        cancellationToken.ThrowIfCancellationRequested();

        options ??= new OverlayOptions();

        var host = _host ?? throw new InvalidOperationException(
          "No OverlayHost is attached: put a Keel.Views.OverlayHost into the root of the window.");

        var content = _views.Create(viewModel) as Control ?? new FallbackView(viewModel.GetType());
        var container = Wrap(content, options);
        var result = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var entry = new Entry(viewModel, container, result);

        _entries.Add(entry);
        host.Show(container, options.CloseOnEscape, options.CloseOnClickOutside, () => result.TrySetResult(null));

        using var registration = cancellationToken.Register(() => result.TrySetResult(null));
        CloseWhenResultIsSet(viewModel, result);

        try
        {
            return await result.Task.ConfigureAwait(true) is TResult value ? value : default;
        }
        finally
        {
            _entries.Remove(entry);
            host.Hide(container);
        }
    }

    private static Border Wrap(Control content, OverlayOptions options)
    {
        content.HorizontalAlignment = options.Placement switch
        {
            OverlayPlacement.Bottom => Avalonia.Layout.HorizontalAlignment.Stretch,
            OverlayPlacement.Right => Avalonia.Layout.HorizontalAlignment.Right,
            OverlayPlacement.Left => Avalonia.Layout.HorizontalAlignment.Left,
            _ => Avalonia.Layout.HorizontalAlignment.Center,
        };

        content.VerticalAlignment = options.Placement switch
        {
            OverlayPlacement.Bottom => Avalonia.Layout.VerticalAlignment.Bottom,
            OverlayPlacement.Right => Avalonia.Layout.VerticalAlignment.Stretch,
            OverlayPlacement.Left => Avalonia.Layout.VerticalAlignment.Stretch,
            _ => Avalonia.Layout.VerticalAlignment.Center,
        };

        if (options.Width is { } width)
        {
            content.Width = width;
        }

        if (options.Height is { } height)
        {
            content.Height = height;
        }

        // Прозрачная подложка ловит ввод, пока оверлей модальный; без неё клики проходят к содержимому.
        return new Border
        {
            Background = options.Modal ? Brushes.Transparent : null,
            Child = content,
        };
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
    /// One open overlay: the view model, the container in the host and the result the caller waits for.
    /// </summary>
    private sealed record Entry(object ViewModel, Control Container, TaskCompletionSource<object?> Result);
}
