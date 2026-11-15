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
            new("ORD-1041", "ООО «Ветер»", 128_400m, "оплачен"),
            new("ORD-1042", "ИП Соколов", 42_000m, "в работе"),
            new("ORD-1043", "ООО «Луч»", 310_500m, "ожидает"),
            new("ORD-1044", "Иванов А.", 7_900m, "оплачен"),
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
        // Части экрана живут в его scope: ключ — строка, значение — модель со своей [View].
        _fragments.KeyFragment.CreateFragment<BadgeViewModel>("Left", "слева");
        _fragments.KeyFragment.CreateFragment<BadgeViewModel>("Right", "справа");

        // Типизированная часть адресуется типом, а данные даёт сам экран.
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
