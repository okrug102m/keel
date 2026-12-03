using System.Diagnostics.CodeAnalysis;

namespace Keel.Abstractions.Views;

/// <summary>
/// View model and view pairs named by a key: <c>[View(typeof(FirstView), Key = "first")]</c> or
/// <c>Bind("first", ...)</c>. The key is only the name of the pair; it is not a route and not a module name.
/// </summary>
public interface IKeyedViewTable
{
    /// <summary>Keys of the pairs, used when a caller needs the list for an error message.</summary>
    IReadOnlyCollection<string> Keys { get; }

    /// <summary>Finds the pair registered under <paramref name="key"/>.</summary>
    /// <param name="key">Key of the pair, compared exactly.</param>
    /// <param name="viewModelType">View model of the pair, valid only when the method returns <c>true</c>.</param>
    /// <param name="viewType">View of the pair, valid only when the method returns <c>true</c>.</param>
    /// <returns><c>true</c> when the key is known.</returns>
    bool TryResolve(
      string key,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewModelType,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType);
}
