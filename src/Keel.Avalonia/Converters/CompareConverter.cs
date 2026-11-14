using System.Globalization;

namespace Keel.Converters;

/// <summary>
/// Comparison the view model does not have to expose: <c>{Binding Count, Converter={StaticResource Compare},
/// ConverterParameter='&gt;=5'}</c> or the <see cref="Operator"/> property plus a numeric parameter.
/// </summary>
public sealed class CompareConverter : ConverterBase<object?, bool>
{
    /// <summary>
    /// Comparison used when the parameter does not start with an operator.
    /// </summary>
    public ComparisonOperator Operator { get; set; } = ComparisonOperator.GreaterOrEqual;

    /// <inheritdoc />
    protected override bool Convert(object? value, object? parameter, CultureInfo culture)
    {
        var comparison = Operator;
        var operand = parameter;

        if (parameter is string text && TryReadOperator(text, out var parsed, out var rest))
        {
            comparison = parsed;
            operand = rest;
        }

        if (value is null || operand is null)
        {
            return comparison switch
            {
                ComparisonOperator.Equal => value is null && operand is null,
                ComparisonOperator.NotEqual => value is null ^ operand is null,
                _ => false,
            };
        }

        var left = ConverterHelpers.Parameter(value, 0d, culture);
        var right = ConverterHelpers.Parameter(operand, 0d, culture);

        return comparison switch
        {
            ComparisonOperator.Equal => left.Equals(right),
            ComparisonOperator.NotEqual => !left.Equals(right),
            ComparisonOperator.Greater => left > right,
            ComparisonOperator.GreaterOrEqual => left >= right,
            ComparisonOperator.Less => left < right,
            ComparisonOperator.LessOrEqual => left <= right,
            _ => false,
        };
    }

    private static bool TryReadOperator(string text, out ComparisonOperator comparison, out object? operand)
    {
        comparison = ComparisonOperator.GreaterOrEqual;
        operand = text;

        foreach (var (prefix, value) in Prefixes)
        {
            if (!text.StartsWith(prefix, StringComparison.Ordinal))
            {
                continue;
            }

            var rest = text[prefix.Length..].Trim();

            if (rest.Length == 0)
            {
                return false;
            }

            comparison = value;
            operand = rest;

            return true;
        }

        return false;
    }

    private static readonly (string Prefix, ComparisonOperator Operator)[] Prefixes =
    [
        (">=", ComparisonOperator.GreaterOrEqual),
        ("<=", ComparisonOperator.LessOrEqual),
        ("!=", ComparisonOperator.NotEqual),
        ("==", ComparisonOperator.Equal),
        (">", ComparisonOperator.Greater),
        ("<", ComparisonOperator.Less),
    ];
}

/// <summary>
/// Comparison <see cref="CompareConverter"/> performs.
/// </summary>
public enum ComparisonOperator
{
    /// <summary>Equal.</summary>
    Equal,

    /// <summary>Not equal.</summary>
    NotEqual,

    /// <summary>Strictly greater.</summary>
    Greater,

    /// <summary>Greater or equal.</summary>
    GreaterOrEqual,

    /// <summary>Strictly less.</summary>
    Less,

    /// <summary>Less or equal.</summary>
    LessOrEqual,
}
