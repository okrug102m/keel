using System.Globalization;
using System.Windows;

namespace Keel.Converters;

/// <summary>
/// <c>bool</c> → <see cref="Visibility"/>. Pass <c>Invert</c> to hide when the value is true, which is what a
/// busy overlay needs.
/// </summary>
public sealed class BoolToVisibilityConverter : ConverterBase<bool, Visibility>
{
    /// <inheritdoc />
    protected override Visibility Convert(bool value, object? parameter, CultureInfo culture)
    {
        var visible = ConverterHelpers.IsInverted(parameter) ? !value : value;

        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <inheritdoc />
    protected override bool ConvertBackCore(Visibility value, object? parameter, CultureInfo culture)
    {
        var visible = value == Visibility.Visible;

        return ConverterHelpers.IsInverted(parameter) ? !visible : visible;
    }
}
