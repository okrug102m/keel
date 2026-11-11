using System.Globalization;

namespace Keel.Converters;

/// <summary>
/// <c>null</c> → <c>true</c>, anything else → <c>false</c>. Pass <c>Invert</c> to test for "not null", which is
/// what a "has a value" hint needs.
/// </summary>
public sealed class NullToBoolConverter : ConverterBase<object?, bool>
{
    /// <inheritdoc />
    protected override bool Convert(object? value, object? parameter, CultureInfo culture)
    {
        var hasValue = value is not null;

        return ConverterHelpers.IsInverted(parameter) ? hasValue : !hasValue;
    }
}
