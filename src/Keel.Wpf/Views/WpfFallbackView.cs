using System.Windows;
using System.Windows.Controls;

namespace Keel.Views;

/// <summary>
/// Shown when no view matches a view model: it names the missing type instead of failing, so a forgotten
/// data template is visible on the screen rather than in the logs.
/// </summary>
public sealed class WpfFallbackView : ContentControl
{
    /// <summary>
    /// Creates the fallback for <paramref name="viewModelType"/>.
    /// </summary>
    public WpfFallbackView(Type viewModelType)
    {
        ArgumentNullException.ThrowIfNull(viewModelType);

        Content = new TextBlock
        {
            Text = $"No view for {viewModelType.FullName}",
            Margin = new Thickness(8),
        };
    }
}
