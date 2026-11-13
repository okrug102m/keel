using System.Windows;
using System.Windows.Input;
using Keel.Abstractions;

namespace Keel.Views;

/// <summary>
/// Routes the desktop back request — the back button of a mouse and the browser-back key — through the Keel
/// chain: the top overlay first, then the nested stack of the current screen, then the root one.
/// </summary>
/// <remarks>
/// A desktop window has no system back button, so the two gestures the platform gives a desktop user are
/// mapped to the same chain a phone uses: one order, one place to look when back does the wrong thing. Put one
/// instance into the root of the window; it draws nothing and takes no space. The router comes from the
/// container of the application, and <see cref="Attach"/> connects it by hand for a custom container.
/// </remarks>
public class BackRequestHandler : FrameworkElement
{
    private IBackRouter? _router;
    private Window? _window;

    /// <summary>
    /// Creates the handler; it takes no space and receives no input of its own.
    /// </summary>
    public BackRequestHandler()
    {
        IsHitTestVisible = false;
        Focusable = false;
        Width = 0;
        Height = 0;

        Loaded += (_, _) => AttachToWindow();
        Unloaded += (_, _) => DetachFromWindow();
    }

    /// <summary>
    /// Connects the handler to the router of the application; the container supplies it when this is not used.
    /// </summary>
    /// <param name="router">Chain that decides what one back step means.</param>
    public void Attach(IBackRouter router)
    {
        ArgumentNullException.ThrowIfNull(router);

        _router = router;
    }

    /// <summary>
    /// Handles one back request; the window events and the tests both come through here.
    /// </summary>
    /// <returns><c>true</c> when the chain closed something and the platform must not act.</returns>
    internal bool GoBack() => _router?.GoBack() == true;

    /// <summary>
    /// True while the handler listens to the window; the tests use it to see attach and detach.
    /// </summary>
    internal bool IsListening => _window != null;

    private void AttachToWindow()
    {
        _router ??= ResolveRouter();
        _window = Window.GetWindow(this);

        if (_window == null)
        {
            return;
        }

        _window.PreviewKeyDown += OnPreviewKeyDown;
        _window.PreviewMouseDown += OnPreviewMouseDown;
    }

    private void DetachFromWindow()
    {
        if (_window == null)
        {
            return;
        }

        _window.PreviewKeyDown -= OnPreviewKeyDown;
        _window.PreviewMouseDown -= OnPreviewMouseDown;
        _window = null;
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs args)
    {
        _ = sender;

        if (args.Key == Key.BrowserBack && GoBack())
        {
            args.Handled = true;
        }
    }

    private void OnPreviewMouseDown(object sender, MouseButtonEventArgs args)
    {
        _ = sender;

        if (args.ChangedButton == MouseButton.XButton1 && GoBack())
        {
            args.Handled = true;
        }
    }

    private static IBackRouter? ResolveRouter()
    {
        return Application.Current is ConfigurableApplication application
          ? application.AppContainer?.GetService(typeof(IBackRouter)) as IBackRouter
          : null;
    }
}
