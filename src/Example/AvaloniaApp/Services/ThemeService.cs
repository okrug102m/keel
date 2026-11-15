using Avalonia;
using Avalonia.Styling;

namespace AvaloniaApp.Services;

/// <summary>
/// Light and dark theme of the application, switched from the shell. The colours themselves live in
/// <c>Theme/Tokens.axaml</c> as two theme dictionaries, so the whole window follows one setting.
/// </summary>
public sealed class ThemeService
{
    private bool _dark;

    /// <summary>Raised when the variant changed, so a view can refresh the text of its switch.</summary>
    public event EventHandler? Changed;

    /// <summary>Whether the dark variant is on.</summary>
    public bool IsDark => _dark;

    /// <summary>Switches the variant and applies it to the running application.</summary>
    /// <returns>Caption of the button that switches it back.</returns>
    public string Toggle()
    {
        _dark = !_dark;
        Apply();
        Changed?.Invoke(this, EventArgs.Empty);

        return Caption;
    }

    /// <summary>Applies the current variant; the application calls it once at startup.</summary>
    public void Apply()
    {
        if (Application.Current is { } application)
        {
            application.RequestedThemeVariant = _dark ? ThemeVariant.Dark : ThemeVariant.Light;
        }
    }

    /// <summary>Caption the switch shows for the other variant.</summary>
    public string Caption => _dark ? Strings.Get("L0226") : Strings.Get("L0274");
}
