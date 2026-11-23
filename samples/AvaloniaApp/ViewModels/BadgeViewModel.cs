using AvaloniaApp.Views;
using Keel.Attributes;
using Keel.Models;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Demo of a keyed slot: two instances of one type with different data on one screen.
/// </summary>
[View(typeof(BadgeView))]
public class BadgeViewModel : Fragment
{
    public BadgeViewModel(string caption)
    {
        Caption = caption;
    }

    public string Caption { get; }
}
