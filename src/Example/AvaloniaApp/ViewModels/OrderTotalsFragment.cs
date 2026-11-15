using AvaloniaApp.Views;
using Keel.Attributes;
using Keel.Models;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Typed part of a screen: it is addressed by its type, not by a key, and the screen that owns it sets the
/// numbers. <c>TypeContent</c> finds it through <c>ITypedFragments</c>.
/// </summary>
[View(typeof(OrderTotalsView))]
public partial class OrderTotalsFragment : Fragment
{
    /// <summary>Number of orders the screen gave to the part.</summary>
    [Observable]
    public partial int Count { get; set; }

    /// <summary>Sum the screen gave to the part.</summary>
    [Observable]
    public partial decimal Total { get; set; }

    [Command]
    private void Reset()
    {
        Count = 0;
        Total = 0;
    }
}
