namespace Keel.Views;

/// <summary>
/// Turns a width into a <see cref="SizeClass"/>.
/// </summary>
/// <remarks>
/// Both packages compile this file, so a screen behaves the same in a WPF window and in an Avalonia window of
/// the same width. The thresholds are the ones the design guidelines of both platforms use; a screen that
/// needs another one should not encode a pixel width of its own.
/// </remarks>
internal static class SizeClassCalculator
{
    /// <summary>Width above which two panes fit.</summary>
    public const double CompactMaxWidth = 600;

    /// <summary>Width above which the full shell fits.</summary>
    public const double NormalMaxWidth = 1024;

    /// <summary>
    /// Class of <paramref name="width"/>; zero and anything narrower than the first threshold is compact, so
    /// a control that has not been arranged yet gets a defined answer.
    /// </summary>
    /// <param name="width">Width of the host in device-independent pixels.</param>
    /// <returns>The class of that width.</returns>
    public static SizeClass For(double width)
    {
        if (width >= NormalMaxWidth)
        {
            return SizeClass.Wide;
        }

        return width >= CompactMaxWidth ? SizeClass.Normal : SizeClass.Compact;
    }
}
