using System.Diagnostics.CodeAnalysis;
using Keel.Abstractions.Navigation;

namespace Keel.Services.Modules;

internal sealed class ScreenGroupBuilder(ModuleBuilder owner, string prefix, ScreenFilterRegistry filters) : IScreenGroupBuilder
{
    public IScreenGroupBuilder Screen<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TViewModel>() where TViewModel : class, IViewModel
    {
        owner.Screen<TViewModel>();
        owner.RouteFromGroup(prefix);
        return this;
    }

    public IScreenGroupBuilder Screen<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TViewModel>(string route) where TViewModel : class, IViewModel
    {
        owner.Screen<TViewModel>();
        owner.RouteFromGroup(prefix, route);
        return this;
    }

    public IScreenGroupBuilder Route(string route)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);
        owner.RouteFromGroup(prefix, route);
        return this;
    }

    public IScreenGroupBuilder UseFilter<TFilter>() where TFilter : class, IScreenFilter
    {
        filters.AddGroup(prefix, typeof(TFilter));
        return this;
    }
}
