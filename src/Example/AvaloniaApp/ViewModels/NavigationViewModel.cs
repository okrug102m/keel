using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Navigation screen: a nested stack of its own, so the demo never replaces the shell. The stack starts at
/// <see cref="NavigatorViewModel"/>, and everything below it is pushed on top and popped back.
/// </summary>
[View(typeof(NavigationView))]
[Route("navigation")]
public partial class NavigationViewModel : ViewModel
{
    /// <summary>Creates the screen and the stack of its work area.</summary>
    /// <param name="navigation">Root stack; the screen takes a nested one for the demo.</param>
    public NavigationViewModel(INavigationService navigation)
    {
        ArgumentNullException.ThrowIfNull(navigation);

        Area = navigation.CreateScope();
    }

    /// <summary>Nested stack the demo runs in.</summary>
    public INavigationService Area { get; }

    /// <inheritdoc />
    public override void OnCreated() =>
      // Свой стек начинается с экрана-хода: он остаётся под остальными и получает результат возврата.
      Area.NavigateToCached<NavigatorViewModel>(Area);
}
