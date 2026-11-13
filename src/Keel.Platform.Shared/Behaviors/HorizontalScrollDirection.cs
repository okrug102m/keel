namespace Keel.Behaviors;

/// <summary>
/// Direction of the <see cref="HorizontalScroll"/> behavior. <see cref="None"/> is the default, so a button
/// without an explicit direction does nothing.
/// </summary>
public enum HorizontalScrollDirection
{
    /// <summary>The behavior is off.</summary>
    None,

    /// <summary>Scrolls the viewport towards the start.</summary>
    Left,

    /// <summary>Scrolls the viewport towards the end.</summary>
    Right,
}
