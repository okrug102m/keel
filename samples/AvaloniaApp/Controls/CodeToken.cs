namespace AvaloniaApp.Controls;

/// <summary>
/// A run of characters of one kind; the highlighter hands them out and the control turns them into inline runs.
/// </summary>
/// <param name="Text">Characters exactly as they appear in the snippet, spacing included.</param>
/// <param name="Kind">Kind that chooses the brush.</param>
public readonly record struct CodeToken(string Text, CodeTokenKind Kind);
