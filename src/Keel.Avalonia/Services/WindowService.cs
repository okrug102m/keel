using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Keel.Abstractions;
using Keel.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services;

/// <summary>
/// <see cref="IWindowService"/> for Avalonia: a window around the view of the view model, shown modal or not,
/// completing when it closes. The view model comes from its own scope, which is disposed with the window.
/// </summary>
public sealed class WindowService : IWindowService
{
    private readonly IServiceProvider _services;
    private readonly IViewFactory _views;

    /// <summary>
    /// Creates the service over the container that owns the windows and the factory that draws them.
    /// </summary>
    public WindowService(IServiceProvider services, IViewFactory views)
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
        cancellationToken.ThrowIfCancellationRequested();

        using var scope = _services.GetRequiredService<IServiceScopeFactory>().CreateScope();
        var viewModel = scope.ServiceProvider.GetRequiredService<TViewModel>();

        // A window view model is owned by the container: its OnCreated/OnDestroy already run with the
        // application. Every other managed object gets the same lifecycle a dialog gets.
        var managed = viewModel is IWindowViewModel ? null : viewModel as IInternalManagedObject;

        try
        {
            if (managed is IServiceProviderHost providerHost)
            {
                providerHost.AttachServices(scope.ServiceProvider);
            }

            managed?.OnCreated();

            var content = _views.Create(viewModel) as Control ?? new FallbackView(viewModel.GetType());

            var window = new WindowView(content)
            {
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                SizeToContent = SizeToContent.WidthAndHeight,
                CanResize = false,
            };

            var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            window.Closed += (_, _) => closed.TrySetResult();

            using var registration = cancellationToken.Register(() => WindowCloser.Close(window));

            if (modal && MainWindow is { } owner)
            {
                await window.ShowDialog(owner).ConfigureAwait(true);
                return;
            }

            window.Show();
            await closed.Task.ConfigureAwait(true);
        }
        finally
        {
            managed?.OnDestroy();
        }
    }
}
