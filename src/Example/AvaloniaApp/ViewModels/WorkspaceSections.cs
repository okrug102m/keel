using AvaloniaApp.Views;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// One section of the work area: cached by the nested stack, so the counter survives a switch to another
/// section and back.
/// </summary>
public abstract partial class WorkspaceSectionViewModel : ViewModel
{
    [Observable]
    private int _count;

    public abstract string Title { get; }

    [Command]
    private void Increment() => Count++;
}

/// <summary>
/// First section of the gallery work area.
/// </summary>
[View(typeof(WorkspaceSectionView))]
public sealed class ChatsSectionViewModel : WorkspaceSectionViewModel
{
    public override string Title => "Chats";
}

/// <summary>
/// Second section: opening it pauses the first one instead of destroying it.
/// </summary>
[View(typeof(WorkspaceSectionView))]
public sealed class ContactsSectionViewModel : WorkspaceSectionViewModel
{
    public override string Title => "Contacts";
}

/// <summary>
/// Third section: a switch back to the first one returns the same instance with its counter.
/// </summary>
[View(typeof(WorkspaceSectionView))]
public sealed class SettingsSectionViewModel : WorkspaceSectionViewModel
{
    public override string Title => "Settings";
}
