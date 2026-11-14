using System.Globalization;

namespace Keel.Converters;

/// <summary>
/// Empty or whitespace string → <c>true</c>. Pass <c>Invert</c> to get "has text".
/// </summary>
public sealed class StringEmptyToBoolConverter : ConverterBase<string?, bool>
{
    /// <inheritdoc />
    protected override bool Convert(string? value, object? parameter, CultureInfo culture)
    {
        var isEmpty = string.IsNullOrWhiteSpace(value);

        return ConverterHelpers.IsInverted(parameter) ? !isEmpty : isEmpty;
    }
}
