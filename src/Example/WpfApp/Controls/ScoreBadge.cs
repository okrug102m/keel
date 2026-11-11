using System.Windows;
using System.Windows.Controls;
using Keel.Attributes;

namespace WpfApp.Controls;

/// <summary>
/// Control whose dependency property comes from the generator: no registration call, no backing field, the
/// changed callback keeps the text in sync. The attached property shows the same for a static holder.
/// </summary>
public partial class ScoreBadge : ContentControl
{
    public ScoreBadge()
    {
        Content = Format(0);
    }

    [DependencyProperty(DefaultValue = 0, BindsTwoWayByDefault = true, Changed = nameof(OnScoreChanged))]
    public partial int Score { get; set; }

    [AttachedProperty(Changed = nameof(OnIsPinnedChanged))]
    public static partial bool GetIsPinned(DependencyObject target);

    public static int PinChanges { get; private set; }

    private static string Format(int score) => $"Score: {score}";

    private static void OnScoreChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is ScoreBadge badge && args.NewValue is int score)
        {
            badge.Content = Format(score);
        }
    }

    private static void OnIsPinnedChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        _ = target;
        _ = args;

        PinChanges++;
    }
}
