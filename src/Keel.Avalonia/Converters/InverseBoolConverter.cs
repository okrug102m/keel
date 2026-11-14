using System.Globalization;

namespace Keel.Converters;

/// <summary>
/// <c>true</c> ↔ <c>false</c>. The platform has no built-in negation, and duplicating it in every view model
/// is worse than one converter.
/// </summary>
public sealed class InverseBoolConverter : ConverterBase<bool, bool>
{
    /// <inheritdoc />
    protected override bool Convert(bool value, object? parameter, CultureInfo culture) => !value;

    /// <inheritdoc />
    protected override bool ConvertBackCore(bool value, object? parameter, CultureInfo culture) => !value;
}
