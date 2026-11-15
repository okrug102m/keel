using AvaloniaApp.Views;
using Keel.Attributes;
using Keel.Collections;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>Level used by the converter row of the behavior screen.</summary>
public enum Priority
{
    /// <summary>Nothing urgent.</summary>
    Low,

    /// <summary>Needs attention.</summary>
    High,
}

/// <summary>
/// Behavior screen: what a view asks from a control without a line of code — visibility, keys, hold, scrolling,
/// focus — plus the converters and a trigger that turns a state into a look.
/// </summary>
[View(typeof(BehaviorsView))]
[Route("behaviors")]
public partial class BehaviorsViewModel : ViewModel
{
    /// <summary>Creates the screen with its strip and its first line of text.</summary>
    public BehaviorsViewModel()
    {
        Log = "Наведите, нажмите, удерживайте — всё это поведения, а не код вьюхи.";
        Size = 1_536;

        for (var index = 1; index <= 12; index++)
        {
            Strip.Add($"Карточка {index}");
        }
    }

    /// <summary>Flips the visibility examples.</summary>
    [Observable]
    public partial bool IsOffline { get; set; }

    /// <summary>The text the Enter key sends.</summary>
    [Observable]
    public partial string? Draft { get; set; }

    /// <summary>What the last behavior did.</summary>
    [Observable]
    public partial string? Log { get; set; }

    /// <summary>Incremented to move the focus back into the field.</summary>
    [Observable]
    public partial int FocusRequest { get; set; }

    /// <summary>Selected row of the list that scrolls into view.</summary>
    [Observable]
    public partial string? Selected { get; set; }

    /// <summary>Level for the enum converter.</summary>
    [Observable]
    public partial Priority Level { get; set; }

    /// <summary>Bytes for the size converter.</summary>
    [Observable]
    public partial long Size { get; set; }

    /// <summary>Cards of the horizontal strip.</summary>
    public ObservableRangeCollection<string> Strip { get; } = [];

    /// <summary>Files dropped or pasted into the zone.</summary>
    public ObservableRangeCollection<string> Files { get; } = [];

    /// <summary>Lines of the log that sticks to the end.</summary>
    public ObservableRangeCollection<string> Lines { get; } = [];

    [Command]
    private void AddLine()
    {
        Lines.Add($"Строка {Lines.Count + 1}");
        Log = "Строка добавлена — ScrollToEnd держит список внизу.";
    }

    [Command]
    private void DoubleClicked() => Log = "Двойной щелчок — DoubleClickCommand.";

    [Command]
    private void Hovered() => Log = "Курсор вошёл — EventToCommand на PointerEntered.";

    [Command]
    private void Shortcut() => Log = "Сочетание клавиш — KeyGesture/KeyBinding.";

    [Command]
    private void Send()
    {
        if (string.IsNullOrWhiteSpace(Draft))
        {
            return;
        }

        Log = $"Отправлено по Enter: «{Draft}»";
        Draft = null;
    }

    [Command]
    private void RequestFocus()
    {
        FocusRequest++;
        Log = "Фокус вернулся в поле — FocusTrigger.";
    }

    [Command]
    private void PressStart() => Log = "Удержание началось — HoldCommand.";

    [Command]
    private void PressEnd() => Log = "Удержание закончилось — ReleaseCommand.";

    [Command]
    private void LongPress() => Log = "Долгое нажатие — LongPressCommand.";

    [Command]
    private void AddFile(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        Files.Add(path);
        Log = $"Файл добавлен: {path}";
    }

    [Command]
    private void AddCard()
    {
        Strip.Add($"Карточка {Strip.Count + 1}");
        Log = "В ленту добавлена карточка — ScrollToEnd держит её внизу.";
    }

    [Command]
    private void SelectLast()
    {
        Selected = Strip.Count > 0 ? Strip[^1] : null;
        Log = "Выбран последний элемент — ScrollToItem прокрутил к нему.";
    }

    [Command]
    private void ToggleOffline()
    {
        IsOffline = !IsOffline;
        Log = IsOffline ? "Состояние: офлайн." : "Состояние: на связи.";
    }
}
