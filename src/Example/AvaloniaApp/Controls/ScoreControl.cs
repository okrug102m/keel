using Avalonia;
using Avalonia.Controls;
using Keel.Attributes;

namespace AvaloniaApp.Controls;

/// <summary>
/// Control whose styled property is generated from a partial property: no registration code, no backing
/// field, the changed callback updates the text.
/// </summary>
public partial class ScoreControl : TextBlock
{
    public ScoreControl()
    {
        Text = Format(0);
    }

    [StyledProperty(DefaultValue = 0, Changed = nameof(OnScoreChanged))]
    public partial int Score { get; set; }

    [DirectProperty]
    public partial string? Caption { get; set; }

    [AttachedProperty]
    public static partial bool GetIsPinned(AvaloniaObject target);

    private static string Format(int score) => $"Score: {score}";

    private void OnScoreChanged(AvaloniaPropertyChangedEventArgs args) => Text = Format(args.GetNewValue<int>());
}
