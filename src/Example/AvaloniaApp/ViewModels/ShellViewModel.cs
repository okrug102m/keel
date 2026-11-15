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

    /// <summary>Creates the shell and its rail.</summary>
    /// <param name="navigation">Root stack; the shell takes a nested one for the work area.</param>
    /// <param name="theme">Light and dark switch of the application.</param>
    public ShellViewModel(INavigationService navigation, ThemeService theme)
    {
        ArgumentNullException.ThrowIfNull(navigation);
        ArgumentNullException.ThrowIfNull(theme);

        _theme = theme;
        Workspace = navigation.CreateScope();
        ThemeCaption = theme.Caption;

        Sections =
        [
            new("Обзор", "home", Open),
            new("Формы", "forms", Open),
            new("Лента", "feed", Open),
            new("Команды", "commands", Open),
            new("Сообщения", "messaging", Open),
            new("Навигация", "navigation", Open),
            new("Мелочи", "misc", Open),
            new("Список и деталь", "detail", Open),
            new("Оверлеи", "overlays", Open),
            new("Диалоги и окна", "dialogs", Open),
            new("Поведения", "behaviors", Open),
            new("Уведомления", "notifications", Open),
            new("Раскладка", "layout", Open),
        ];
    }

    /// <summary>Nested stack of the work area.</summary>
    public INavigationService Workspace { get; }

    /// <summary>Sections of the rail, in order.</summary>
    public ObservableCollection<ShellSection> Sections { get; }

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

    private void Open(string route)
    {
        foreach (var section in Sections)
        {
            section.IsActive = string.Equals(section.Route, route, StringComparison.Ordinal);
        }

        _ = Workspace.NavigateToAsync(route);
    }
}
