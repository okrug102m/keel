using AvaloniaMobile.Views;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaMobile.ViewModels;

/// <summary>
/// Dialog of the head: it is drawn as an overlay by the dialog host of the mobile application, and the caller
/// receives its result.
/// </summary>
[View(typeof(DialogView))]
public partial class DialogViewModel : DialogViewModel<string>
{
    [Command]
    private void Accept() => Close("accepted");

    [Command]
    private void Decline() => Cancel();
}
