using Avalonia;
using Avalonia.Controls;
using Keel.Abstractions;

namespace Keel.Views;

/// <summary>
/// Shows the current screen of an <see cref="INavigationService"/> — the work area of a shell, or the whole
/// content of a window. The views come from the same <c>[View]</c> templates as the root screen.
/// </summary>
/// <remarks>
/// The control subscribes to <see cref="INavigationService.Navigated"/> while it is in the visual tree and
/// unsubscribes when it leaves, so a closed window or a hidden work area holds no subscription. It works in a
/// window and in the single view of a mobile application, where there are no windows at all.
/// </remarks>
public class NavigationHost : ContentControl
{
    /// <summary>
    /// Identifies the <see cref="Service"/> property.
    /// </summary>
    public static readonly StyledProperty<INavigationService?> ServiceProperty =
      AvaloniaProperty.Register<NavigationHost, INavigationService?>(nameof(Service));

    private INavigationService? _subscribedTo;

    /// <summary>
    /// Stack whose current screen is shown; <c>null</c> shows nothing.
    /// </summary>
    public INavigationService? Service
    {
        get => GetValue(ServiceProperty);
        set => SetValue(ServiceProperty, value);
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Subscribe();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        Unsubscribe();
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == ServiceProperty)
        {
            Unsubscribe();
            Subscribe();
        }
    }

    private void Subscribe()
    {
        if (_subscribedTo is not null || Service is not { } service)
        {
            return;
        }

        _subscribedTo = service;
        service.Navigated += OnNavigated;
        Content = service.Current;
    }

    private void Unsubscribe()
    {
        if (_subscribedTo is null)
        {
            return;
        }

        _subscribedTo.Navigated -= OnNavigated;
        _subscribedTo = null;
    }

    private void OnNavigated(IViewModel viewModel) => Content = viewModel;
}
