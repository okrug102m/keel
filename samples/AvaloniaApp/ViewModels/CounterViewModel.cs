using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Cached screen: the stack keeps the instance, so a second visit resumes it instead of building a new one and
/// the counter survives the return.
/// </summary>
[View(typeof(CounterView))]
public partial class CounterViewModel : ViewModel, INavigationAware
{
    private INavigationService? _area;

    /// <summary>Value that has to survive a return and a second visit.</summary>
    [Observable]
    public partial int Count { get; set; }

    /// <inheritdoc />
    public void OnNavigatedTo(object? parameter)
    {
        if (parameter is INavigationService area)
        {
            _area = area;
        }

        // Entering a cached screen again is a resume, not a creation: the value is already there.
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
    private void Increment() => Count++;

    [Command]
    private async Task CloseAsync()
    {
        if (_area is { } area)
        {
            await area.BackAsync(Count).ConfigureAwait(true);
        }
    }
}
