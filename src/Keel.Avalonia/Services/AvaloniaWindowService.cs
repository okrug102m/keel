using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using Keel.Abstractions;
using Keel.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Services;

/// <summary>
/// <see cref="IWindowService"/> for Avalonia: a window around the view of the view model, shown modal or not,
/// completing when it closes. The view model comes from its own scope, which is disposed with the window.
/// </summary>
public sealed class AvaloniaWindowService : IWindowService
{
    private readonly IServiceProvider _services;
    private readonly IViewFactory _views;

    /// <summary>
    /// Creates the service over the container that owns the windows and the factory that draws them.
    /// </summary>
    public AvaloniaWindowService(IServiceProvider services, IViewFactory views)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(views);

        _services = services;
        _views = views;
    }

    private static Window? MainWindow =>
      (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

    /// <inheritdoc />
    public async Task ShowAsync<TViewModel>(bool modal = false, CancellationToken cancellationToken = default)
      where TViewModel : class
    {
        using var scope = _services.GetRequiredService<IServiceScopeFactory>().CreateScope();
        var viewModel = scope.ServiceProvider.GetRequiredService<TViewModel>();
        var content = _views.Create(viewModel) as Control ?? new FallbackView(viewModel.GetType());

        var window = new Window
        {
            Content = content,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            SizeToContent = SizeToContent.WidthAndHeight,
            CanResize = false,
        };

        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        window.Closed += (_, _) => closed.TrySetResult();

        using var registration = cancellationToken.Register(() => Dispatcher.UIThread.Post(window.Close));

        if (modal && MainWindow is { } owner)
        {
            await window.ShowDialog(owner).ConfigureAwait(true);
            return;
        }

        window.Show();
        await closed.Task.ConfigureAwait(true);
    }
}
