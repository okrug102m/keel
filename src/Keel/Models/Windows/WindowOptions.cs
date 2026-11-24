

namespace Keel.Models.Windows;

/// <summary>
/// Everything a window needs besides its view model, so one call decides the size, the title and the way the
/// window appears instead of a second API per combination.
/// </summary>
public sealed record WindowOptions
{
    /// <summary>
    /// Identity of the window: opening a window with the same id raises the open one instead of creating a
    /// second, and <see cref="RememberPlacement"/> stores the state under it.
    /// </summary>
    public string? Id { get; init; }

    /// <summary>
    /// Title of the window; <c>null</c> takes <see cref="Keel.Abstractions.Views.IWindowTitle.Title"/> from the view model.
    /// </summary>
    public string? Title { get; init; }

    /// <summary>
    /// When true the window blocks its owner until it closes.
    /// </summary>
    public bool Modal { get; init; }

    /// <summary>
    /// When false the window has a fixed size.
    /// </summary>
    public bool Resizable { get; init; } = true;

    /// <summary>
    /// When true the window grows to its content, and <see cref="Width"/> and <see cref="Height"/> are upper
    /// bounds rather than the fixed size.
    /// </summary>
    public bool SizeToContent { get; init; }

    /// <summary>Width of the window, or its maximum when <see cref="SizeToContent"/> is on.</summary>
    public double? Width { get; init; }

    /// <summary>Height of the window, or its maximum when <see cref="SizeToContent"/> is on.</summary>
    public double? Height { get; init; }

    /// <summary>Smallest allowed width.</summary>
    public double? MinWidth { get; init; }

    /// <summary>Smallest allowed height.</summary>
    public double? MinHeight { get; init; }

    /// <summary>
    /// Where the window appears; a saved state overrides it when <see cref="RememberPlacement"/> is on.
    /// </summary>
    public WindowPlacement Placement { get; init; } = WindowPlacement.CenterOwner;

    /// <summary>
    /// When true the size and the position are restored from <see cref="Keel.Abstractions.Stores.IWindowPlacementStore"/> and saved back
    /// when the window closes. Needs <see cref="Id"/>.
    /// </summary>
    public bool RememberPlacement { get; init; }
}
