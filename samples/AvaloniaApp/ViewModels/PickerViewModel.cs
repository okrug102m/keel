using AvaloniaApp.Services;
using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Screen that takes a parameter and returns a result: the parameter arrives in <c>OnNavigatedTo</c>, the
/// answer goes back through <c>Back(result)</c> and lands in <c>OnNavigatedBack</c> of the previous screen.
/// </summary>
[View(typeof(PickerView))]
public partial class PickerViewModel : ViewModel, INavigationAware
{
    private INavigationService? _area;

    /// <summary>Text the parameter carried.</summary>
    [Observable]
    public partial string? Question { get; set; }

    /// <inheritdoc />
    public void OnNavigatedTo(object? parameter)
    {
        if (parameter is INavigationService area)
        {
            _area = area;
            Question = Strings.Get("L0103");
        }
    }

    /// <inheritdoc />
    public void OnNavigatedFrom()
    {
    }

    /// <inheritdoc />
    public void OnNavigatedBack(object? result)
    {
        _ = result;
    }

    [Command]
    private async Task AcceptAsync()
    {
        if (_area is { } area)
        {
            await area.BackAsync(Strings.Get("L0324")).ConfigureAwait(true);
        }
    }

    [Command]
    private async Task DeclineAsync()
    {
        if (_area is { } area)
        {
            await area.BackAsync(Strings.Get("L0334")).ConfigureAwait(true);
        }
    }
}
