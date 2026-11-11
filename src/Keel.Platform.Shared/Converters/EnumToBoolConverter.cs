using System.Globalization;

namespace Keel.Converters;

/// <summary>
/// Equality between the bound enum value and the parameter, which is the usual radio-button binding
/// (<c>{Binding Mode, Converter={StaticResource EnumToBool}, ConverterParameter=Advanced}</c>).
/// </summary>
public sealed class EnumToBoolConverter : ConverterBase<object?, bool>
{
    /// <inheritdoc />
    protected override bool Convert(object? value, object? parameter, CultureInfo culture)
    {
        var equal = Enum.Equals(value, parameter)
          || (value != null && parameter != null
            && string.Equals(value.ToString(), parameter.ToString(), StringComparison.OrdinalIgnoreCase));

        return ConverterHelpers.IsInverted(parameter: null) ? !equal : equal;
    }

    /// <inheritdoc />
    protected override object? ConvertBackCore(bool value, object? parameter, CultureInfo culture) => value ? parameter : null;
}
