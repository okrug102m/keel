using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Keel.Abstractions;

namespace Keel.Views;

/// <summary>
/// Routes the system back request — the hardware button or the gesture of the platform — through the Keel
/// chain: the top overlay first, then the nested stack of the current screen, then the root one.
/// </summary>
/// <remarks>
/// <para>
/// Put one instance into the root of the window or of the single view; it draws nothing and takes no space.
/// The router comes from the container of the application, and <see cref="Attach"/> connects it by hand for
/// an application with its own container.
/// </para>
/// <para>
/// When the chain does not handle the request the event stays unhandled, so the platform does what it would
/// have done without Keel: closes the single view or returns to the previous activity.
/// </para>
/// </remarks>
public class BackRequestHandler : Control
{
    private IBackRouter? _router;
    private TopLevel? _topLevel;
    private bool _attachedByHand;

    /// <summary>
    /// Creates the handler; it takes no space and receives no input of its own.
    /// </summary>
    public BackRequestHandler()
    {
        IsHitTestVisible = false;
        Focusable = false;
        Width = 0;
        Height = 0;
    }

    /// <summary>
    /// Connects the handler to the router of the application; the container supplies it when this is not used.
    /// </summary>
    /// <param name="router">Chain that decides what one back step means.</param>
    public void Attach(IBackRouter router)
    {
        ArgumentNullException.ThrowIfNull(router);

        _router = router;
        _attachedByHand = true;
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        _router ??= ResolveRouter();
        _topLevel = TopLevel.GetTopLevel(this);

        if (_topLevel is not null)
        {
            _topLevel.BackRequested += OnBackRequested;
        }
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);

        if (_topLevel is not null)
        {
            _topLevel.BackRequested -= OnBackRequested;
            _topLevel = null;
        }

        // The router found in the container is released with the tree: after a container change it has
        // to be found again instead of remaining from the previous one.
        if (!_attachedByHand)
        {
            _router = null;
        }
    }

    /// <summary>
    /// Handles one back request; the platform event and the tests both come through here.
    /// </summary>
    /// <returns><c>true</c> when the chain closed something and the platform must not act.</returns>
    internal bool GoBack() => _router?.GoBack() == true;

    /// <summary>
    /// True while the handler listens to the top level; the tests use it to see attach and detach.
    /// </summary>
    internal bool IsListening => _topLevel is not null;

    private void OnBackRequested(object? sender, RoutedEventArgs args)
    {
        _ = sender;
        args.Handled = GoBack();
    }

    private static IBackRouter? ResolveRouter()
    {
        // The composition root is a contract, not a concrete application class: that is how the handler finds
        // the router in an application with its own container as well.
        return Application.Current is IKeelApplication { Services: { } services }
          ? services.GetService(typeof(IBackRouter)) as IBackRouter
          : null;
    }
}
