using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Screen with unsaved changes: it refuses to be left while the draft is dirty. The refusal happens before the
/// stack changes, so the screen stays exactly as it was.
/// </summary>
[View(typeof(DraftView))]
public partial class DraftViewModel : ViewModel, INavigationAware, INavigationGuard
{
    private INavigationService? _area;

    /// <summary>Whether the draft has unsaved changes.</summary>
    [Observable]
    public partial bool IsDirty { get; set; }

    /// <summary>What the last attempt to leave did.</summary>
    [Observable]
    public partial string? Status { get; set; }

    /// <inheritdoc />
    public void OnNavigatedTo(object? parameter)
    {
        if (parameter is INavigationService area)
        {
            _area = area;
        }

        Status ??= "Изменений нет: уйти можно.";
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

    /// <summary>
    /// Asked before the screen is paused or destroyed; a refused answer leaves the stack untouched.
    /// </summary>
    public Task<bool> CanLeaveAsync(CancellationToken cancellationToken = default) =>
      Task.FromResult(!IsDirty);

    [Command]
    private void ToggleDirty()
    {
        IsDirty = !IsDirty;
        Status = IsDirty ? "Есть несохранённые изменения: уход будет отклонён." : "Изменений нет: уйти можно.";
    }

    [Command]
    private async Task LeaveAsync()
    {
        if (_area is not { } area)
        {
            return;
        }

        await area.BackAsync("черновик").ConfigureAwait(true);

        // BackAsync прошёл только если guard разрешил; иначе экран остался на месте.
        Status = IsDirty
          ? "Уход отклонён: сначала сохраните или снимите флажок."
          : "Экран закрыт.";
    }
}
