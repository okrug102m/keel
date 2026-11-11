using System.Windows;

namespace Keel.Views;

/// <summary>
/// Window container used by the dialog and window services: one child element, which is the view the view
/// factory produced.
/// </summary>
public class WindowView : Window
{
    /// <summary>
    /// Creates the window around <paramref name="content"/>.
    /// </summary>
    public WindowView(FrameworkElement content)
    {
        ArgumentNullException.ThrowIfNull(content);

        Content = content;
    }
}
