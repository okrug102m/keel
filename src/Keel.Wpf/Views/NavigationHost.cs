using System.Windows;
using System.Windows.Controls;
using Keel.Abstractions;

namespace Keel.Views;

/// <summary>
/// Shows the current screen of an <see cref="INavigationService"/> — the work area of a shell, or the whole
/// content of a window. The views come from the same <c>[View]</c> templates as the root screen.
/// </summary>
/// <remarks>
/// The control subscribes to <see cref="INavigationService.Navigated"/> while it is loaded and unsubscribes
/// when it is unloaded, so a closed window or a hidden work area holds no subscription.
/// </remarks>
public class NavigationHost : ContentControl
{
    /// <summary>
    /// Identifies the <see cref="Service"/> property.
    /// </summary>
    public static readonly DependencyProperty ServiceProperty = DependencyProperty.Register(
      nameof(Service),
      typeof(INavigationService),
      typeof(NavigationHost),
      new PropertyMetadata(null, OnServiceChanged));

    private INavigationService? _subscribedTo;

    /// <summary>
    /// Creates the host and starts following the stack when it is loaded.
    /// </summary>
    public NavigationHost()
    {
        Loaded += (_, _) => Subscribe();
        Unloaded += (_, _) => Unsubscribe();
    }

    /// <summary>
    /// Stack whose current screen is shown; <c>null</c> shows nothing.
    /// </summary>
    public INavigationService? Service
    {
        get => (INavigationService?)GetValue(ServiceProperty);
        set => SetValue(ServiceProperty, value);
    }

    private static void OnServiceChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
    {
        var host = (NavigationHost)sender;

        host.Unsubscribe();
        host.Subscribe();
    }

    private void Subscribe()
    {
        if (_subscribedTo != null || Service is not { } service)
        {
            return;
        }

        _subscribedTo = service;
        service.Navigated += OnNavigated;
        Content = service.Current;
    }

    private void Unsubscribe()
    {
        if (_subscribedTo == null)
        {
            return;
        }

        _subscribedTo.Navigated -= OnNavigated;
        _subscribedTo = null;
    }

    private void OnNavigated(IViewModel viewModel) => Content = viewModel;
}
