using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Entry of the nested stack: it pushes the screens of the demo and receives the result they return. The stack
/// arrives as the navigation parameter, because a screen works with the stack of the area it belongs to.
/// </summary>
[View(typeof(NavigatorView))]
public partial class NavigatorViewModel : ViewModel, INavigationAware
{
    private INavigationService? _area;

    /// <summary>What the last screen returned.</summary>
    [Observable]
    public partial string? Result { get; set; }

    /// <summary>Line under the buttons.</summary>
    [Observable]
    public partial string? Status { get; set; }

    /// <summary>Pushes a screen that takes a parameter and returns a value.</summary>
    [Command]
    private async Task PickAsync()
    {
        if (_area is { } area)
        {
            await area.NavigateToAsync<PickerViewModel>(area).ConfigureAwait(true);
        }
    }

    /// <summary>Opens a cached screen: the second visit returns the same instance with its counter.</summary>
    [Command]
    private void OpenCounter()
    {
        if (_area is { } area)
        {
            area.NavigateToCached<CounterViewModel>(area);
            Status = "Счётчик открыт. Вернитесь и откройте снова — значение останется.";
        }
    }

    /// <summary>Opens a screen that refuses to be left while it holds unsaved changes.</summary>
    [Command]
    private void OpenDraft()
    {
        if (_area is { } area)
        {
            _ = area.NavigateToAsync<DraftViewModel>(area);
        }
    }

    /// <inheritdoc />
    public void OnNavigatedTo(object? parameter)
    {
        if (parameter is INavigationService area)
        {
            _area = area;
        }

        Status ??= "Выберите шаг: параметр, кэш или guard.";
    }

    /// <inheritdoc />
    public void OnNavigatedFrom()
    {
    }

    /// <inheritdoc />
    public void OnNavigatedBack(object? result)
    {
        Result = result?.ToString() ?? "ничего";
        Status = "Экран вернул результат — OnNavigatedBack.";
    }
}
