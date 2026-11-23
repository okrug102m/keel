using AvaloniaApp.Services;
using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.Collections;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Master and detail on one screen: the list is the master, the selected order is the detail. In a narrow
/// place the detail takes the screen and the back gesture closes it first.
/// </summary>
[View(typeof(DetailView))]
[Route("detail")]
public partial class DetailViewModel : ViewModel
{
    private readonly IFragmentService _fragments;

    /// <summary>Creates the screen with its list of orders.</summary>
    /// <param name="fragments">Fragments of the screen, created when it is shown.</param>
    public DetailViewModel(IFragmentService fragments)
    {
        ArgumentNullException.ThrowIfNull(fragments);

        _fragments = fragments;

        Orders =
        [
            new("ORD-1041", "ООО «Ветер»", 128_400m, Strings.Get("L0333")),
            new("ORD-1042", "ИП Соколов", 42_000m, Strings.Get("L0321")),
            new("ORD-1043", "ООО «Луч»", 310_500m, Strings.Get("L0331")),
            new("ORD-1044", "Иванов А.", 7_900m, Strings.Get("L0333")),
        ];
    }

    /// <summary>Rows of the master pane.</summary>
    public ObservableRangeCollection<OrderRow> Orders { get; }

    /// <summary>Selected row; <c>null</c> means the compact place shows the master alone.</summary>
    [Observable]
    public partial OrderRow? Selected { get; set; }

    /// <summary>Whether nothing is selected, so the detail pane shows a placeholder.</summary>
    [DependsOn(nameof(Selected))]
    public bool HasNoSelection => Selected == null;

    /// <inheritdoc />
    public override void OnCreated()
    {
        // Parts of a screen live in its scope: a string key and a model with its own [View].
        _fragments.KeyFragment.CreateFragment<BadgeViewModel>("Left", Strings.Get("L0339"));
        _fragments.KeyFragment.CreateFragment<BadgeViewModel>("Right", Strings.Get("L0340"));

        // A typed part is addressed by its type, and the screen supplies the data.
        var totals = _fragments.TypeFragment.GetOrCreate<OrderTotalsFragment>();

        totals.Count = Orders.Count;
        totals.Total = Orders.Sum(order => order.Total);
    }

    [Command]
    private void CloseDetail() => Selected = null;
}

/// <summary>One order of the master pane.</summary>
/// <param name="Number">Order number.</param>
/// <param name="Client">Who placed it.</param>
/// <param name="Total">Amount.</param>
/// <param name="Status">Stage of the order.</param>
public sealed record OrderRow(string Number, string Client, decimal Total, string Status)
{
    /// <summary>Amount with the currency sign.</summary>
    public string TotalText => $"{Total:N0} ₽";
}
