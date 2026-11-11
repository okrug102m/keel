using System.Globalization;

namespace Keel.Converters;

/// <summary>
/// <c>null</c> → hidden, anything else → visible. Pass <c>Invert</c> for the opposite, which is the usual
/// "show the placeholder while there is no value" case.
/// </summary>
public sealed class NullToVisibilityConverter : ConverterBase<object?, bool>
{
    /// <inheritdoc />
    protected override bool Convert(object? value, object? parameter, CultureInfo culture)
    {
        var visible = value is not null;

        return ConverterHelpers.IsInverted(parameter) ? !visible : visible;
    }
}
