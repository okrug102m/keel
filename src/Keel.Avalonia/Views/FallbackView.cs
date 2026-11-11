using Avalonia.Controls;

namespace Keel.Views;

/// <summary>
/// Last resort for a view model without a view: an empty box that names the type, so a missing mapping is
/// visible in the window instead of a silent blank area.
/// </summary>
public sealed class FallbackView : ContentControl
{
    /// <summary>
    /// Creates the fallback for <paramref name="viewModelType"/>.
    /// </summary>
    public FallbackView(Type viewModelType)
    {
        ArgumentNullException.ThrowIfNull(viewModelType);

        ViewModelType = viewModelType;
        Content = $"No view for {viewModelType.FullName}";
    }

    /// <summary>
    /// Type that has no view.
    /// </summary>
    public Type ViewModelType { get; }
}
