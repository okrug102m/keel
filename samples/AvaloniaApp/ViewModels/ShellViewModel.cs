using System.Collections.ObjectModel;
using AvaloniaApp.Services;
using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Shell of the application: the rail of sections on the left and the work area on the right. The work area is
/// its own navigation stack, so a section is paused when the user switches and resumed when they come back.
/// </summary>
[View(typeof(ShellView))]
public partial class ShellViewModel : ViewModel
{
    private readonly ThemeService _theme;
    private string _activeRoute = "home";

    /// <summary>Creates the shell and its rail.</summary>
    /// <param name="navigation">Root stack; the shell takes a nested one for the work area.</param>
    /// <param name="theme">Light and dark switch of the application.</param>
    /// <param name="extraSections">Sections a platform head adds; empty on the desktop.</param>
    public ShellViewModel(
      INavigationService navigation,
      ThemeService theme,
      IEnumerable<IShellSection> extraSections)
    {
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(extraSections);

        _theme = theme;
        Workspace = navigation.CreateScope();
        ThemeCaption = theme.Caption;
        LanguageCaption = Strings.IsEnglish ? "Русский" : "English";

        Sections =
        [
            new("L0143", "home", Open),
            new("L0297", "forms", Open),
            new("L0120", "feed", Open),
            new("L0111", "commands", Open),
            new("L0242", "messaging", Open),
            new("L0131", "navigation", Open),
            new("L0123", "misc", Open),
            new("L0251", "detail", Open),
            new("L0148", "overlays", Open),
            new("L0070", "dialogs", Open),
            new("L0192", "behaviors", Open),
            new("L0277", "notifications", Open),
            new("L0219", "layout", Open),
            new("L0354", "code", Open),
        ];

        // Head sections come after the shared ones: on the desktop the collection is empty and the rail stays the same.
        foreach (var section in extraSections)
        {
            Sections.Add(new ShellSection(section.TitleKey, section.Route, Open));
        }
    }

    /// <summary>Nested stack of the work area.</summary>
    public INavigationService Workspace { get; }

    /// <summary>Sections of the rail, in order.</summary>
    public ObservableCollection<ShellSection> Sections { get; }

    /// <summary>Caption of the language switch: the language the press brings.</summary>
    [Observable]
    public partial string? LanguageCaption { get; set; }

    /// <summary>Caption of the theme switch.</summary>
    [Observable]
    [Accessible("Тема оформления")]
    public partial string? ThemeCaption { get; set; }

    /// <inheritdoc />
    public override void OnCreated() => Open("home");

    /// <summary>
    /// Opens a section by route; the smoke run and the shell both come here, so a route works from the first
    /// build without a single screen type being named.
    /// </summary>
    /// <param name="route">Route declared by <c>[Route]</c> on the screen.</param>
    public void OpenRoute(string route) => Open(route);

    [Command]
    private void ToggleTheme() => ThemeCaption = _theme.Toggle();

    /// <summary>
    /// Switches the table the interface reads. The markup follows the resources by itself; the screen is opened
    /// again so the texts its view model composed are built in the new language.
    /// </summary>
    [Command]
    private void ToggleLanguage()
    {
        Strings.Use(!Strings.IsEnglish);
        LanguageCaption = Strings.IsEnglish ? "Русский" : "English";
        ThemeCaption = _theme.Caption;

        foreach (var section in Sections)
        {
            section.Refresh();
        }

        Open(_activeRoute);
    }

    private void Open(string route)
    {
        _activeRoute = route;

        foreach (var section in Sections)
        {
            section.IsActive = string.Equals(section.Route, route, StringComparison.Ordinal);
        }

        _ = Workspace.NavigateToAsync(route);
    }
}
