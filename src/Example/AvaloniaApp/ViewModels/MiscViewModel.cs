using System.Diagnostics.CodeAnalysis;
using AvaloniaApp.Views;
using Keel.Attributes;
using Keel.Collections;
using Keel.Services;
using Keel.Tasks;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Small helpers of a screen: a debounced field, a throttled button, a background task whose failure reaches
/// the application, and the last few behaviors that had no place of their own.
/// </summary>
[View(typeof(MiscView))]
[Route("misc")]
[SuppressMessage(
  "Design",
  "CA1001:Types that own disposable fields should be disposable",
  Justification = "The screen releases the debouncer in OnDestroy; its lifetime is the screen scope of the container.")]
public partial class MiscViewModel : ViewModel
{
    private readonly Debouncer _debounce = new();
    private readonly Throttler _throttle = new();

    /// <summary>Creates the screen with its first line of text.</summary>
    public MiscViewModel()
    {
        Log = "Печатайте в поле: работа откладывается на 400 мс и выполняется один раз.";
        StickToBottom = true;
    }

    /// <summary>Text of the debounced field.</summary>
    [Observable]
    public partial string? Query { get; set; }

    /// <summary>What the last helper did.</summary>
    [Observable]
    public partial string? Log { get; set; }

    /// <summary>Set to move the focus into the field, cleared by the next request.</summary>
    [Observable]
    public partial bool FocusFlag { get; set; }

    /// <summary>Whether the line is collapsed.</summary>
    [Observable]
    public partial bool Collapsed { get; set; }

    /// <summary>Whether the conditional style is on.</summary>
    [Observable]
    public partial bool Highlight { get; set; }

    /// <summary>Whether the log follows its end even when the user scrolled up.</summary>
    [Observable]
    public partial bool StickToBottom { get; set; }

    /// <summary>Whether the background task fails on purpose.</summary>
    [Observable]
    public partial bool Fail { get; set; }

    /// <summary>Lines of the log.</summary>
    public ObservableRangeCollection<string> Lines { get; } = [];

    /// <summary>Debounced: only the last keystroke survives the window.</summary>
    partial void OnQueryChanged(string? value) =>
      _debounce.Debounce(TimeSpan.FromMilliseconds(400), () => Log = $"Применён запрос: «{value}»");

    /// <summary>Throttled: the first press goes through, the next ones inside the window do not.</summary>
    [Command]
    private void Throttled()
    {
        var ran = _throttle.Throttle(
          TimeSpan.FromMilliseconds(800),
          () =>
          {
              Lines.Add($"Сработало в {DateTimeOffset.Now:HH:mm:ss}");
              Log = "Throttler пропустил нажатие.";
          });

        if (!ran)
        {
            Log = "Нажатие слишком частое — Throttler его отбросил.";
        }
    }

    /// <summary>
    /// Starts work that nobody awaits; a failure reaches the application through the receiver configured at
    /// startup instead of disappearing.
    /// </summary>
    [Command]
    private void Fire() => RunInBackgroundAsync().FireAndForget(exception => Log = $"Фоновая операция упала: {exception.Message}");

    /// <summary>Moves the focus into the field: the flag drops and rises again.</summary>
    [Command]
    private async Task RequestFocusAsync()
    {
        FocusFlag = false;
        await Task.Delay(60).ConfigureAwait(true);
        FocusFlag = true;
        Log = "Фокус отправлен в поле.";
    }

    [Command]
    private void ToggleCollapsed()
    {
        Collapsed = !Collapsed;
        Log = Collapsed ? "Строка свёрнута." : "Строка развёрнута.";
    }

    [Command]
    private void ToggleHighlight()
    {
        Highlight = !Highlight;
        Log = Highlight ? "Условный стиль включён." : "Условный стиль выключен.";
    }

    [Command]
    private void ToggleFail()
    {
        Fail = !Fail;
        Log = Fail ? "Следующая фоновая задача упадёт нарочно." : "Фоновая задача пройдёт без ошибки.";
    }

    [Command]
    private void AddLine()
    {
        Lines.Add($"Строка {Lines.Count + 1}");
        Log = "Строка добавлена.";
    }

    /// <inheritdoc />
    public override void OnDestroy()
    {
        _debounce.Dispose();

        base.OnDestroy();
    }

    private async Task RunInBackgroundAsync()
    {
        await Task.Delay(600).ConfigureAwait(true);

        if (Fail)
        {
            throw new InvalidOperationException("фоновая операция сломалась нарочно");
        }

        Lines.Add($"Фоновая работа завершена в {DateTimeOffset.Now:HH:mm:ss}");
        Log = "Фоновая работа дошла до конца.";
    }
}
