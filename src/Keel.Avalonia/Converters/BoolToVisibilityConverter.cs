using System.Globalization;

namespace Keel.Converters;

/// <summary>
/// <c>bool</c> → <c>IsVisible</c>. The target property is a bool, so the converter only renames the value and
/// keeps an <c>Invert</c> parameter.
/// </summary>
public sealed class BoolToVisibilityConverter : ConverterBase<bool, bool>
{
    /// <inheritdoc />
    protected override bool Convert(bool value, object? parameter, CultureInfo culture)
    {
        return ConverterHelpers.IsInverted(parameter) ? !value : value;
    }

    /// <inheritdoc />
    protected override bool ConvertBackCore(bool value, object? parameter, CultureInfo culture)
    {
        return ConverterHelpers.IsInverted(parameter) ? !value : value;
    }
}
