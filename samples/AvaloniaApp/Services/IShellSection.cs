namespace AvaloniaApp.Services;

/// <summary>
/// Extra section a platform head adds to the rail of the shell: the desktop shows the same rail without it, and a
/// head that has something of its own — the web ports, for one — contributes the link without touching the demo.
/// </summary>
public interface IShellSection
{
    /// <summary>Key of the caption in the text table of the demo.</summary>
    string TitleKey { get; }

    /// <summary>Route the section opens; the screen declares the same text with <c>[Route]</c>.</summary>
    string Route { get; }
}
