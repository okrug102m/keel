using System.Globalization;

namespace Keel.Converters;

/// <summary>
/// <c>bool</c> → <c>IsVisible</c>. Avalonia's visibility is a bool, so the converter is a rename with an
/// <c>Invert</c> parameter; the WPF twin returns <c>Visibility</c>.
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
