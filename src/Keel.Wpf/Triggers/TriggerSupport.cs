using System.Windows;

namespace Keel.Triggers;

/// <summary>
/// Shared plumbing of the WPF triggers: what counts as "on", and how a style is swapped in and restored
/// without losing the style the element already had.
/// </summary>
internal static class TriggerSupport
{
    private static readonly DependencyProperty AppliedStyleProperty =
      DependencyProperty.RegisterAttached("AppliedStyle", typeof(Style), typeof(TriggerSupport), new PropertyMetadata(null));

    private static readonly DependencyProperty SavedStyleProperty =
      DependencyProperty.RegisterAttached("SavedStyle", typeof(Style), typeof(TriggerSupport), new PropertyMetadata(null));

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

        return value != null
          && expected != null
          && string.Equals(
            Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture),
            Convert.ToString(expected, System.Globalization.CultureInfo.InvariantCulture),
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Puts <paramref name="style"/> on the element while <paramref name="active"/> is true and restores the
    /// style the element had before when the condition goes off. A hand written style is never lost.
    /// </summary>
    public static void Apply(FrameworkElement element, Style style, bool active)
    {
        var applied = (Style?)element.GetValue(AppliedStyleProperty);

        if (active)
        {
            if (ReferenceEquals(applied, style))
            {
                return;
            }

            if (applied is null)
            {
                element.SetValue(SavedStyleProperty, element.Style);
            }

            element.Style = style;
            element.SetValue(AppliedStyleProperty, style);

            return;
        }

        if (!ReferenceEquals(applied, style))
        {
            return;
        }

        element.Style = (Style?)element.GetValue(SavedStyleProperty);
        element.ClearValue(AppliedStyleProperty);
        element.ClearValue(SavedStyleProperty);
    }

    /// <summary>
    /// Releases the style when the element leaves the tree, so a recycled container starts clean.
    /// </summary>
    public static void RemoveOnUnload(FrameworkElement element, Style style)
    {
        Keel.Behaviors.BehaviorSupport.OnUnloaded(element, () => Apply(element, style, active: false));
    }
}
