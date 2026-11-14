using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;

namespace Keel.Converters;

/// <summary>
/// Base for a one-way Avalonia converter: the typed <c>Convert</c> overload receives the value only when it
/// matches <typeparamref name="TIn"/>, and a value of another type yields
/// <see cref="AvaloniaProperty.UnsetValue"/> instead of an exception in the binding.
/// </summary>
/// <remarks>
/// The reverse conversion goes through <see cref="ConvertBackCore"/>: a converter that supports it overrides
/// the method, and Avalonia calls it only for a two-way binding.
/// </remarks>
public abstract class ConverterBase<TIn, TOut> : IValueConverter
{
    /// <inheritdoc />
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is TIn typed)
        {
            return Convert(typed, parameter, culture);
        }

        return value is null && default(TIn) is null
          ? Convert(default!, parameter, culture)
          : AvaloniaProperty.UnsetValue;
    }

    /// <summary>
    /// Converts a value of type <typeparamref name="TIn"/>.
    /// </summary>
    protected abstract TOut Convert(TIn value, object? parameter, CultureInfo culture);

    /// <inheritdoc />
    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is TOut typed ? ConvertBackCore(typed, parameter, culture) : AvaloniaProperty.UnsetValue;
    }

    /// <summary>
    /// Reverse conversion; the default keeps the value as is.
    /// </summary>
    protected virtual TIn? ConvertBackCore(TOut value, object? parameter, CultureInfo culture) => default;
}
