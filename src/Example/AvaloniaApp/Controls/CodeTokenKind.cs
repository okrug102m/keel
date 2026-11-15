namespace AvaloniaApp.Controls;

/// <summary>
/// What a piece of a snippet is, which is all the colouring needs: the kind chooses the brush and nothing else.
/// </summary>
public enum CodeTokenKind
{
    /// <summary>Everything that is not worth a colour of its own.</summary>
    Text,

    /// <summary>Keyword of the language, such as <c>private</c> or <c>await</c>.</summary>
    Keyword,

    /// <summary>Name of a type or of an attribute.</summary>
    Type,

    /// <summary>String or character literal.</summary>
    Literal,

    /// <summary>Numeric literal.</summary>
    Number,

    /// <summary>Comment of either language.</summary>
    Comment,

    /// <summary>Name of an XML tag.</summary>
    Tag,

    /// <summary>Name of an XML attribute.</summary>
    Attribute,

    /// <summary>Markup extension inside a value, such as <c>{Binding Name}</c>.</summary>
    Markup,
}
