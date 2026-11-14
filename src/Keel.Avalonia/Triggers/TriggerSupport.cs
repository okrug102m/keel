using Avalonia.Controls;
using Avalonia.Styling;

namespace Keel.Triggers;

/// <summary>
/// Shared plumbing of the triggers: what counts as "on", and how a style is added and removed without
/// touching the control's own styles.
/// </summary>
internal static class TriggerSupport
{
    /// <summary>
    /// Truthiness the triggers use: <c>false</c>, <c>null</c>, an empty string, zero and an empty collection are
    /// off; everything else is on.
    /// </summary>
    public static bool IsOn(object? value)
    {
        return value switch
        {
            null => false,
            bool flag => flag,
            string text => !string.IsNullOrWhiteSpace(text),
            int number => number != 0,
            double number => number != 0d,
            decimal number => number != 0m,
            long number => number != 0L,
            System.Collections.IEnumerable sequence => sequence.GetEnumerator().MoveNext(),
            _ => true,
        };
    }

    /// <summary>
    /// Equality the data triggers use: <see cref="object.Equals(object?, object?)"/> first, then the invariant
    /// string form, so an enum bound as text still matches its name.
    /// </summary>
    public static bool AreEqual(object? value, object? expected)
    {
        if (Equals(value, expected))
        {
            return true;
        }

        return value is not null
          && expected is not null
          && string.Equals(
            Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture),
            Convert.ToString(expected, System.Globalization.CultureInfo.InvariantCulture),
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Adds <paramref name="style"/> while <paramref name="active"/> is true and removes it otherwise; the
    /// control keeps the styles it declares itself.
    /// </summary>
    public static void Apply(Control control, Style style, bool active)
    {
        var applied = control.Styles.Contains(style);

        if (active && !applied)
        {
            control.Styles.Add(style);
        }
        else if (!active && applied)
        {
            _ = control.Styles.Remove(style);
        }
    }
}
