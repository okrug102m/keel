using System.Globalization;
using System.Windows;

namespace Keel.Converters;

/// <summary>
/// <c>null</c> → hidden, anything else → visible; <c>Invert</c> gives the "show the placeholder" case.
/// </summary>
public sealed class NullToVisibilityConverter : ConverterBase<object?, Visibility>
{
    /// <inheritdoc />
    protected override Visibility Convert(object? value, object? parameter, CultureInfo culture)
    {
        var visible = value is not null;

        if (ConverterHelpers.IsInverted(parameter))
        {
            visible = !visible;
        }

        return visible ? Visibility.Visible : Visibility.Collapsed;
    }
}
