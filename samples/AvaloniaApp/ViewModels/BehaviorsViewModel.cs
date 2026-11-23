using AvaloniaApp.Services;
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
        Log = Strings.Get("L0130");
        Size = 1_536;

        for (var index = 1; index <= 12; index++)
        {
            Strip.Add(Strings.Format("L2001", index));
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
        Lines.Add(Strings.Format("L2002", Lines.Count + 1));
        Log = Strings.Get("L0259");
    }

    [Command]
    private void DoubleClicked() => Log = Strings.Get("L0060");

    [Command]
    private void Hovered() => Log = Strings.Get("L0116");

    [Command]
    private void Shortcut() => Log = Strings.Get("L0248");

    [Command]
    private void Send()
    {
        if (string.IsNullOrWhiteSpace(Draft))
        {
            return;
        }

        Log = Strings.Format("L2003", Draft);
        Draft = null;
    }

    [Command]
    private void RequestFocus()
    {
        FocusRequest++;
        Log = Strings.Get("L0289");
    }

    [Command]
    private void PressStart() => Log = Strings.Get("L0281");

    [Command]
    private void PressEnd() => Log = Strings.Get("L0280");

    [Command]
    private void LongPress() => Log = Strings.Get("L0075");

    [Command]
    private void AddFile(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        Files.Add(path);
        Log = Strings.Format("L2004", path);
    }

    [Command]
    private void AddCard()
    {
        Strip.Add(Strings.Format("L2001", Strip.Count + 1));
        Log = Strings.Get("L0041");
    }

    [Command]
    private void SelectLast()
    {
        Selected = Strip.Count > 0 ? Strip[^1] : null;
        Log = Strings.Get("L0052");
    }

    [Command]
    private void ToggleOffline()
    {
        IsOffline = !IsOffline;
        Log = IsOffline ? Strings.Get("L0244") : Strings.Get("L0243");
    }
}
