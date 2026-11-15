using Avalonia.Controls;
using Keel.Localization;

namespace Keel.Views;

/// <summary>
/// Last resort for a view model without a view: an empty box that names the type, so a missing mapping is
/// visible in the window instead of a silent blank area.
/// </summary>
public sealed class FallbackView : ContentControl
{
    /// <summary>
    /// Creates the fallback without a type; it names the type of whatever data context it receives.
    /// </summary>
    public FallbackView()
    {
        DataContextChanged += (_, _) => Refresh();
    }

    /// <summary>
    /// Creates the fallback for <paramref name="viewModelType"/>.
    /// </summary>
    public FallbackView(Type viewModelType)
      : this()
    {
        ArgumentNullException.ThrowIfNull(viewModelType);

        ViewModelType = viewModelType;
    }

    /// <summary>
    /// Type that has no view; when it is null the data context of the control is used.
    /// </summary>
    public Type? ViewModelType
    {
        get;
        set
        {
            field = value;
            Refresh();
        }
    }

    private void Refresh()
    {
        var type = ViewModelType ?? DataContext?.GetType();

        Content = type is null ? KeelResources.ViewMissingAny() : KeelResources.ViewMissing(type.FullName ?? type.Name);
    }
}
