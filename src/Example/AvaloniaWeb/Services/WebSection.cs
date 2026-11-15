namespace AvaloniaApp.Services;

/// <summary>
/// The section the web head adds to the rail: the ports of the browser, which have no place on the desktop.
/// </summary>
public sealed class WebSection : IShellSection
{
    /// <summary>Creates the section.</summary>
    /// <param name="titleKey">Key of the caption in the text table of the demo.</param>
    /// <param name="route">Route the section opens.</param>
    public WebSection(string titleKey, string route)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(titleKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(route);

        TitleKey = titleKey;
        Route = route;
    }

    /// <inheritdoc />
    public string TitleKey { get; }

    /// <inheritdoc />
    public string Route { get; }
}
