using System.Diagnostics.CodeAnalysis;

namespace Keel.Abstractions.Views;

/// <summary>
/// Views of an application: the view model type and the view used to render it.
/// </summary>
/// <remarks>
/// The registration generator writes this table from the <c>[View]</c> attributes of the assembly, so the
/// factory is a comparison of types at run time — no attribute lookup and no type name assembly lookup. An
/// application without generated views gets a table that knows none, and the factory shows a fallback view.
/// </remarks>
public interface IViewTable
{
    /// <summary>Finds the view registered for <paramref name="viewModelType"/>.</summary>
    /// <param name="viewModelType">View model type to render.</param>
    /// <param name="viewType">View behind the model, valid only when the method returns <c>true</c>.</param>
    /// <returns><c>true</c> when the model has a registered view.</returns>
    bool TryResolve(
      Type viewModelType,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType);
}
