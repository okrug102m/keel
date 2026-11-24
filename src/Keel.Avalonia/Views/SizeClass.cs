namespace Keel.Views;

/// <summary>
/// Width class of the place a screen is shown in: a phone, a narrow window or a full desktop. One screen
/// declares a layout for each class instead of guessing from a fixed width.
/// </summary>
public enum SizeClass
{
    /// <summary>Narrower than 600 device-independent pixels: one column, one pane.</summary>
    Compact,

    /// <summary>From 600 to 1024: two panes, the third one on demand.</summary>
    Normal,

    /// <summary>1024 and wider: the whole shell — a rail, a list and the content next to it.</summary>
    Wide,
}
