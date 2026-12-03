using AvaloniaApp.Modules.Orders.Views;

namespace AvaloniaApp.Modules.Orders;

/// <summary>Keyed fragment of the module; <c>KeyContent</c> finds it by the pair key.</summary>
[View(typeof(OrderBadgeView), Key = "module-badge")]
public partial class OrderBadgeFragment : Fragment
{
    /// <summary>Caption of the badge.</summary>
    public string Caption { get; } = "keyed fragment";
}
