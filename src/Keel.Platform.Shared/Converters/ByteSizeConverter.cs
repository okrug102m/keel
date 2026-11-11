using System.Globalization;

namespace Keel.Converters;

/// <summary>
/// Bytes → readable size: <c>1536</c> → <c>1.5 KB</c>. The parameter sets the number of decimals (default 1).
/// </summary>
public sealed class ByteSizeConverter : ConverterBase<long, string>
{
    private static readonly string[] Units = ["B", "KB", "MB", "GB", "TB", "PB"];

    /// <inheritdoc />
    protected override string Convert(long value, object? parameter, CultureInfo culture)
    {
        var decimals = Math.Clamp(ConverterHelpers.Parameter(parameter, 1, culture), 0, 4);
        var size = (double)Math.Abs(value);
        var unit = 0;

        while (size >= 1024 && unit < Units.Length - 1)
        {
            size /= 1024;
            unit++;
        }

        var sign = value < 0 ? "-" : string.Empty;

        return string.Format(culture, "{0}{1:0." + new string('#', decimals) + "} {2}", sign, size, Units[unit]);
    }
}
