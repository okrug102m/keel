using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services.Navigation;

/// <summary>
/// Creates the scope and the screen of one navigation move, then records the screen owner. The factory is
/// the only place that knows how a <see cref="NavigationElement"/> is born.
/// </summary>
internal sealed class NavigationFactory
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly object _owner;

    public NavigationFactory(IServiceScopeFactory scopeFactory, object owner)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _owner = owner ?? throw new ArgumentNullException(nameof(owner));
    }

    public NavigationElement Create(Type viewModelType, object? parameter, bool cached)
    {
        var element = NavigationElement.Create(_scopeFactory.CreateScope(), viewModelType, parameter, cached);

        if (ScreenOwnership.TryClaim(element.ViewModel, _owner))
        {
            return element;
        }

        element.Scope.Dispose();

        throw new InvalidOperationException(
          $"Screen '{element.ViewModel.GetType().Name}' already belongs to another navigation stack.");
    }
}
