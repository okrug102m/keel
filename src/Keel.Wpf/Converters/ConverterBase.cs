using System.Globalization;
using System.Windows.Data;

namespace Keel.Converters;

/// <summary>
/// Base for a WPF converter: the typed <c>Convert</c> receives the value only when it matches
/// <typeparamref name="TIn"/>, and anything else yields <see cref="Binding.DoNothing"/> instead of an exception.
/// </summary>
public abstract class ConverterBase<TIn, TOut> : IValueConverter
{
    /// <inheritdoc />
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is TIn typed)
        {
            return Convert(typed, parameter, culture);
        }

        return value is null && default(TIn) is null ? Convert(default!, parameter, culture) : Binding.DoNothing;
    }

    /// <inheritdoc />
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is TOut typed ? ConvertBackCore(typed, parameter, culture) : Binding.DoNothing;
    }

    /// <summary>
    /// Converts a value of type <typeparamref name="TIn"/>.
    /// </summary>
    protected abstract TOut Convert(TIn value, object? parameter, CultureInfo culture);

    /// <summary>
    /// Reverse conversion; the default keeps the value as is.
    /// </summary>
    protected virtual TIn? ConvertBackCore(TOut value, object? parameter, CultureInfo culture) => default;
}
