using System.Globalization;

namespace Keel.Converters;

/// <summary>
/// Shared entry point of the converters: turns the converter parameter XAML passes as a string into the
/// requested type, and answers "should I invert" the same way in every converter.
/// </summary>
public static class ConverterHelpers
{
    /// <summary>
    /// Reads the <c>Invert</c> flag from a parameter; <c>true</c>, <c>Invert</c> and <c>!false</c> all turn
    /// inversion on, everything else keeps it off.
    /// </summary>
    public static bool IsInverted(object? parameter)
    {
        return parameter switch
        {
            bool flag => flag,
            string text => text.Equals("true", StringComparison.OrdinalIgnoreCase)
              || text.Equals("invert", StringComparison.OrdinalIgnoreCase)
              || text.Equals("!", StringComparison.Ordinal),
            _ => false,
        };
    }

    /// <summary>
    /// Converts <paramref name="parameter"/> to <typeparamref name="T"/>; when nothing sensible is passed, the
    /// fallback is returned instead of throwing.
    /// </summary>
    public static T Parameter<T>(object? parameter, T fallback, CultureInfo? culture = null)
    {
        if (parameter is T typed)
        {
            return typed;
        }

        if (parameter is string text)
        {
            try
            {
                return (T)Convert.ChangeType(text, typeof(T), culture ?? CultureInfo.InvariantCulture);
            }
            catch (Exception exception) when (exception is FormatException or InvalidCastException or OverflowException)
            {
                return fallback;
            }
        }

        return parameter is IConvertible convertible
          ? SafeConvert(convertible, fallback, culture ?? CultureInfo.InvariantCulture)
          : fallback;
    }

    private static T SafeConvert<T>(IConvertible value, T fallback, CultureInfo culture)
    {
        try
        {
            return (T)Convert.ChangeType(value, typeof(T), culture);
        }
        catch (Exception exception) when (exception is FormatException or InvalidCastException or OverflowException)
        {
            return fallback;
        }
    }
}
