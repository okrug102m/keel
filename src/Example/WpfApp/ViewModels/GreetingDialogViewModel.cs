using Keel.Attributes;
using Keel.ViewModels;
using WpfApp.Views;

namespace WpfApp.ViewModels;

/// <summary>
/// Demo of a dialog with a typed result: it closes itself and the caller receives the string.
/// </summary>
[View(typeof(GreetingDialogView))]
public partial class GreetingDialogViewModel : DialogViewModel<string>
{
    [Observable]
    public partial string? Name { get; set; }

    [RelayCommand]
    private void Accept() => Close(Name ?? string.Empty);

    [RelayCommand]
    private void Decline() => Cancel();
}
