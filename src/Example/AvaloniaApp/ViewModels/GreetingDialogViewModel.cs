using AvaloniaApp.Views;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Dialog with a typed result: it closes itself and the caller receives the string. The name in <c>[Dialog]</c>
/// lets the same dialog be opened by route, and <c>[View]</c> is what the data templates are built from.
/// </summary>
[View(typeof(GreetingDialogView))]
[Dialog("greeting")]
public partial class GreetingDialogViewModel : DialogViewModel<string>
{
    /// <summary>What the user typed.</summary>
    [Observable]
    [Accessible("Имя")]
    public partial string? Name { get; set; }

    [Command]
    private void Accept() => Close(Name ?? string.Empty);

    [Command]
    private void Decline() => Cancel();
}
