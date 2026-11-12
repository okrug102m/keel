using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Keel.Views;

/// <summary>
/// Root of a window that can show overlays: the application content is its ordinary children, and the
/// overlays opened through <c>IOverlayService</c> are added on top of them.
/// </summary>
/// <remarks>
/// The host finds the service through the container of the application and registers itself, so the markup
/// needs no name and the service needs no reference to the view. Escape is handled while the key travels down
/// the tree, so a text field inside an overlay cannot swallow it.
/// </remarks>
public class OverlayHost : Panel
{
    private readonly List<Overlay> _overlays = [];

    /// <summary>
    /// Creates the host and starts listening for Escape.
    /// </summary>
    public OverlayHost()
    {
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        AttachedToVisualTree += (_, _) => AttachService();
    }

    /// <summary>
    /// Adds <paramref name="overlay"/> on top of everything already in the host.
    /// </summary>
    /// <param name="overlay">Ready container produced by the service.</param>
    /// <param name="closeOnEscape">Whether Escape closes this overlay.</param>
    /// <param name="closeOnOutsideClick">Whether a press outside its content closes it.</param>
    /// <param name="close">Action that closes the overlay.</param>
    public void Show(Control overlay, bool closeOnEscape, bool closeOnOutsideClick, Action close)
    {
        ArgumentNullException.ThrowIfNull(overlay);
        ArgumentNullException.ThrowIfNull(close);

        _overlays.Add(new Overlay(overlay, closeOnEscape, closeOnOutsideClick, close));
        Children.Add(overlay);

        if (closeOnOutsideClick)
        {
            overlay.AddHandler(PointerPressedEvent, OnOutsidePressed, RoutingStrategies.Tunnel);
        }

        // Фокус на контейнере: иначе нажатый Escape не пройдёт через хост.
        overlay.Focusable = true;
        overlay.Focus();
    }

    /// <summary>
    /// Removes <paramref name="overlay"/> from the host; an overlay that is not open is ignored.
    /// </summary>
    /// <param name="overlay">Container that was passed to <see cref="Show"/>.</param>
    public void Hide(Control overlay)
    {
        ArgumentNullException.ThrowIfNull(overlay);

        var index = _overlays.FindIndex(candidate => ReferenceEquals(candidate.Content, overlay));

        if (index < 0)
        {
            return;
        }

        _overlays.RemoveAt(index);
        overlay.RemoveHandler(PointerPressedEvent, OnOutsidePressed);
        Children.Remove(overlay);
    }

    /// <summary>
    /// Measures the content and every overlay into the same box.
    /// </summary>
    /// <param name="availableSize">Size offered by the parent.</param>
    /// <returns>The largest desired size of the children.</returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        var desired = default(Size);

        foreach (var child in Children)
        {
            child.Measure(availableSize);

            desired = new Size(
              Math.Max(desired.Width, child.DesiredSize.Width),
              Math.Max(desired.Height, child.DesiredSize.Height));
        }

        return desired;
    }

    /// <summary>
    /// Arranges every child — content and overlays — into the whole host.
    /// </summary>
    /// <param name="finalSize">Size the parent gave.</param>
    /// <returns>The arranged size.</returns>
    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in Children)
        {
            child.Arrange(new Rect(finalSize));
        }

        return finalSize;
    }

    private void AttachService()
    {
        if (Application.Current is not ConfigurableApplication application
          || application.AppContainer?.GetService(typeof(Abstractions.IOverlayService)) is not Services.OverlayService service)
        {
            return;
        }

        service.Attach(this);
    }

    private void OnKeyDown(object? sender, KeyEventArgs args)
    {
        _ = sender;

        if (args.Key != Key.Escape)
        {
            return;
        }

        var target = _overlays.LastOrDefault(overlay => overlay.CloseOnEscape);

        if (target == null)
        {
            return;
        }

        args.Handled = true;
        target.Close();
    }

    private void OnOutsidePressed(object? sender, PointerPressedEventArgs args)
    {
        if (sender is not Control overlay || !ReferenceEquals(args.Source, overlay))
        {
            return;
        }

        if (_overlays.Find(candidate => ReferenceEquals(candidate.Content, overlay)) is { CloseOnOutsideClick: true } entry)
        {
            entry.Close();
        }
    }

    /// <summary>
    /// One overlay on the stack: the container, its dismissal flags and the action that closes it.
    /// </summary>
    private sealed record Overlay(Control Content, bool CloseOnEscape, bool CloseOnOutsideClick, Action Close);
}
