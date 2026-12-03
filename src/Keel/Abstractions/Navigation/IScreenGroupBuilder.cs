namespace Keel.Abstractions.Navigation;

/// <summary>Registers screens under a common route prefix and shares filters between them.</summary>
public interface IScreenGroupBuilder
{
    /// <summary>Adds a screen; its default route is the group prefix.</summary>
    /// <typeparam name="TViewModel">Screen type.</typeparam>
    IScreenGroupBuilder Screen<[System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicConstructors)] TViewModel>() where TViewModel : class, Models.IViewModel;

    /// <summary>Adds a screen with a route relative to the group prefix.</summary>
    /// <typeparam name="TViewModel">Screen type.</typeparam>
    /// <param name="route">Route relative to the prefix.</param>
    IScreenGroupBuilder Screen<[System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicConstructors)] TViewModel>(string route) where TViewModel : class, Models.IViewModel;

    /// <summary>Overrides the route of the last screen in this group.</summary>
    /// <param name="route">Route relative to the group prefix.</param>
    IScreenGroupBuilder Route(string route);

    /// <summary>Adds a filter for every screen of this group.</summary>
    /// <typeparam name="TFilter">Filter type with a public constructor.</typeparam>
    IScreenGroupBuilder UseFilter<TFilter>() where TFilter : class, IScreenFilter;
}
