using AvaloniaApp.Views;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Command screen: one method becomes a command, and the attribute decides whether it can run at the same time,
/// takes a parameter or needs a cancel button.
/// </summary>
[View(typeof(CommandsView))]
[Route("commands")]
public partial class CommandsViewModel : ViewModel
{
    /// <summary>Creates the screen with its first line of text.</summary>
    public CommandsViewModel()
    {
        Status = "Команды объявлены методами; свойства команд пишет генератор.";
        Draft = "привет";
    }

    /// <summary>Counter the commands change.</summary>
    [Observable]
    public partial int Counter { get; set; }

    /// <summary>Line that tells what the last command did.</summary>
    [Observable]
    public partial string? Status { get; set; }

    /// <summary>Text the parameter command receives.</summary>
    [Observable]
    public partial string? Draft { get; set; }

    /// <summary>Only allowed while something was counted; the attribute points at the predicate.</summary>
    [DependsOn(nameof(Counter))]
    private bool CanReset => Counter > 0;

    [Command]
    private void Increment()
    {
        Counter++;
        Status = $"Счётчик: {Counter}";
    }

    [Command]
    private void Append(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        Status = $"Параметр команды: «{text}»";
    }

    [Command(CanExecute = nameof(CanReset))]
    private void Reset()
    {
        Counter = 0;
        Status = "Счётчик сброшен.";
    }

    /// <summary>
    /// Long job with a cancel button next to it: the generator writes <c>SaveCancelCommand</c>, which is enabled
    /// while the job runs.
    /// </summary>
    [Command(WithCancelCommand = true)]
    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        Status = "Сохранение началось…";

        await Task.Delay(1500, cancellationToken).ConfigureAwait(true);

        Counter += 10;
        Status = "Сохранено: счётчик вырос на 10.";
    }

    /// <summary>Runs alongside itself: two presses both reach the counter.</summary>
    [Command(AllowConcurrent = true)]
    private async Task CountSlowlyAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(400, cancellationToken).ConfigureAwait(true);

        Counter++;
        Status = $"Параллельная команда добавила единицу: {Counter}";
    }
}
