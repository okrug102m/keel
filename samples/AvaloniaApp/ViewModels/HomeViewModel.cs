using AvaloniaApp.Services;
using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.Models;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// First screen: what the demo can show, and what the running application itself declares it can do. The
/// capability set is a property of the application, not of the operating system, so a view asks it instead of
/// asking which platform it runs on.
/// </summary>
[View(typeof(HomeView))]
[Route("home")]
public partial class HomeViewModel : ViewModel
{
    private readonly ThemeService _theme;

    /// <summary>Creates the screen over the capabilities the container declares.</summary>
    /// <param name="capabilities">What the running application can do.</param>
    /// <param name="theme">Light and dark switch of the application.</param>
    public HomeViewModel(ICapabilityService capabilities, ThemeService theme)
    {
        ArgumentNullException.ThrowIfNull(capabilities);
        ArgumentNullException.ThrowIfNull(theme);

        _theme = theme;
        ThemeCaption = theme.Caption;
        Features = Describe(capabilities);
    }

    /// <summary>Every capability the framework knows, with the answer of this application.</summary>
    public IReadOnlyList<CapabilityRow> Features { get; }

    /// <summary>Caption of the theme switch.</summary>
    [Observable]
    [Accessible("Тема оформления")]
    public partial string? ThemeCaption { get; set; }

    [Command]
    private void ToggleTheme() => ThemeCaption = _theme.Toggle();

    private static IReadOnlyList<CapabilityRow> Describe(ICapabilityService capabilities) =>
    [
        new(Strings.Get("L0257"), nameof(Capability.OpenLink), capabilities.IsAvailable(Capability.OpenLink)),
        new(Strings.Get("L0195"), nameof(Capability.Share), capabilities.IsAvailable(Capability.Share)),
        new(Strings.Get("L0040"), nameof(Capability.Clipboard), capabilities.IsAvailable(Capability.Clipboard)),
        new(Strings.Get("L0277"), nameof(Capability.Notifications), capabilities.IsAvailable(Capability.Notifications)),
        new(Strings.Get("L0051"), nameof(Capability.PickFiles), capabilities.IsAvailable(Capability.PickFiles)),
        new(Strings.Get("L0104"), nameof(Capability.TakePhoto), capabilities.IsAvailable(Capability.TakePhoto)),
    ];
}

/// <summary>One row of the capability table: the name, the flag and the answer of the application.</summary>
/// <param name="Title">What the capability is called on the screen.</param>
/// <param name="Key">Name of the flag in <see cref="Capability"/>.</param>
/// <param name="Available">Whether this application declared it.</param>
public sealed record CapabilityRow(string Title, string Key, bool Available)
{
    /// <summary>Text of the pill on the right.</summary>
    public string Status => Strings.Get(Available ? "L0326" : "L0329");
}
