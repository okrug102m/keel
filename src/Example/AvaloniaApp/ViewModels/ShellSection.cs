using Keel.Attributes;
using Keel.Models;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// One section of the shell rail: a title, a route and whether it is the open one. The command walks the
/// nested stack of the work area by route, without naming the screen type.
/// </summary>
public partial class ShellSection : BindableBase
{
    private readonly Action<string> _open;

    /// <summary>Creates a section of the rail.</summary>
    /// <param name="title">What the rail shows.</param>
    /// <param name="route">Route the section opens.</param>
    /// <param name="open">Callback that moves the work area.</param>
    public ShellSection(string title, string route, Action<string> open)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(route);
        ArgumentNullException.ThrowIfNull(open);

        Title = title;
        Route = route;
        _open = open;
    }

    /// <summary>Caption in the rail.</summary>
    public string Title { get; }

    /// <summary>Route this section opens.</summary>
    public string Route { get; }

    /// <summary>Whether this is the open section; the rail highlights it.</summary>
    [Observable]
    public partial bool IsActive { get; set; }

    [Command]
    private void Open() => _open(Route);
}
