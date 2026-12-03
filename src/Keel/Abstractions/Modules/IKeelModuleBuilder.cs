using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Abstractions.Modules;

/// <summary>
/// Registrations of one module. The typed members name the screens and fragments of the module; the string
/// members name a keyed pair declared with <c>[View(..., Key = "...")]</c> or <c>Bind</c>.
/// </summary>
public interface IKeelModuleBuilder
{
    /// <summary>The container the module adds its services to.</summary>
    IServiceCollection Services { get; }

    /// <summary>Registers a screen of the module.</summary>
    /// <typeparam name="TViewModel">Concrete screen view model.</typeparam>
    /// <returns>The same builder, for chaining.</returns>
    IKeelModuleBuilder Screen<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TViewModel>()
      where TViewModel : class, IViewModel;

    /// <summary>Registers a fragment of the module.</summary>
    /// <typeparam name="TFragment">Concrete fragment.</typeparam>
    /// <returns>The same builder, for chaining.</returns>
    IKeelModuleBuilder Fragment<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TFragment>()
      where TFragment : class, IFragment;

    /// <summary>Registers a dialog of the module.</summary>
    /// <typeparam name="TDialog">Concrete dialog view model.</typeparam>
    /// <typeparam name="TResult">Result the dialog returns.</typeparam>
    /// <returns>The same builder, for chaining.</returns>
    IKeelModuleBuilder Dialog<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TDialog, TResult>()
      where TDialog : DialogViewModel<TResult>;

    /// <summary>Registers an overlay of the module.</summary>
    /// <typeparam name="TViewModel">Concrete overlay view model.</typeparam>
    /// <typeparam name="TResult">Result the overlay returns.</typeparam>
    /// <returns>The same builder, for chaining.</returns>
    IKeelModuleBuilder Overlay<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TViewModel, TResult>()
      where TViewModel : DialogViewModel<TResult>;

    /// <summary>
    /// Registers the screen behind a keyed pair. The route defaults to the key; <see cref="Route"/> replaces it.
    /// The key must name an <see cref="IViewModel"/> pair.
    /// </summary>
    /// <param name="key">Key of the pair.</param>
    /// <returns>The same builder, for chaining.</returns>
    IKeelModuleBuilder Screen(string key);

    /// <summary>Registers the fragment behind a keyed pair.</summary>
    /// <param name="key">Key of the pair.</param>
    /// <returns>The same builder, for chaining.</returns>
    IKeelModuleBuilder Fragment(string key);

    /// <summary>Overrides the route of the screen registered last, typed or keyed.</summary>
    /// <param name="route">Route text.</param>
    /// <returns>The same builder, for chaining.</returns>
    IKeelModuleBuilder Route(string route);

    /// <summary>Registers screens under a common route prefix with shared filters.</summary>
    /// <param name="prefix">Route prefix of the group.</param>
    /// <param name="configure">Registers the screens and filters of the group.</param>
    IKeelModuleBuilder MapGroup(string prefix, Action<Navigation.IScreenGroupBuilder> configure);

    /// <summary>Adds a filter for every screen of the module.</summary>
    /// <typeparam name="TFilter">Filter type.</typeparam>
    IKeelModuleBuilder UseFilter<TFilter>() where TFilter : class, Navigation.IScreenFilter;
}
