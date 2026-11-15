namespace AvaloniaApp.Controls;

/// <summary>
/// Language a snippet is written in; the control colours one and leaves the other as plain text.
/// </summary>
public enum CodeSyntax
{
    /// <summary>C#: keywords, types, strings, numbers and comments of an attribute-driven view model.</summary>
    CSharp,

    /// <summary>XAML: tags, attributes, values and markup extensions.</summary>
    Xaml,
}
