using System.Diagnostics.CodeAnalysis;

namespace Keel.Abstractions.Views;

/// <summary>
/// Pairs a view model and its view by the name of the view model. The registration generator writes the
/// default resolver from the <c>[View]</c> attributes and the convention <c>XViewModel</c> -> <c>XView</c>.
/// </summary>
/// <remarks>
/// A name is only the name of a pair. It is not a route and not a module name.
/// </remarks>
public interface INameViewResolver
{
    /// <summary>Names known to the resolver, sorted, for an error message.</summary>
    IReadOnlyCollection<string> Names { get; }

    /// <summary>Finds the pair by name.</summary>
    /// <param name="name">Full type name, or the short name when it is unique.</param>
    /// <param name="viewModelType">View model of the pair, valid only when the method returns <c>true</c>.</param>
    /// <param name="viewType">View of the pair, valid only when the method returns <c>true</c>.</param>
    /// <returns><c>true</c> when the name is known and unique.</returns>
    bool TryResolve(
      string name,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewModelType,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType);

    /// <summary>Finds the pair by view model type.</summary>
    /// <param name="viewModelType">View model type.</param>
    /// <param name="viewType">View of the pair, valid only when the method returns <c>true</c>.</param>
    /// <returns><c>true</c> when the type has a pair.</returns>
    bool TryResolve(
      Type viewModelType,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType);
}
