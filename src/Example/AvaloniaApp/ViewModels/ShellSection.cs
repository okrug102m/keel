using AvaloniaApp.Services;
using Keel.Attributes;
using Keel.Models;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// One section of the shell rail: a title, a route and whether it is the open one. The title is a key of the
/// text table, so switching the language renames the rail without rebuilding it.
/// </summary>
public partial class ShellSection : BindableBase
{
    private readonly Action<string> _open;

    /// <summary>Creates a section of the rail.</summary>
    /// <param name="titleKey">Key of the title in the text table.</param>
    /// <param name="route">Route the section opens.</param>
    /// <param name="open">Callback that moves the work area.</param>
    public ShellSection(string titleKey, string route, Action<string> open)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(titleKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(route);
        ArgumentNullException.ThrowIfNull(open);

        TitleKey = titleKey;
        Route = route;
        _open = open;
    }

    /// <summary>Key of the title in the text table.</summary>
    public string TitleKey { get; }

    /// <summary>Caption in the rail, in the current language.</summary>
    public string Title => Strings.Get(TitleKey);

    /// <summary>Route this section opens.</summary>
    public string Route { get; }

    /// <summary>Whether this is the open section; the rail highlights it.</summary>
    [Observable]
    public partial bool IsActive { get; set; }

    [Command]
    private void Open() => _open(Route);

    /// <summary>Raises the title again after the language changed.</summary>
    public void Refresh() => OnPropertyChanged(nameof(Title));
}
