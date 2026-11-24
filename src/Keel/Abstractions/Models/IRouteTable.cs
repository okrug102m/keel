using System.Diagnostics.CodeAnalysis;


namespace Keel.Abstractions.Models;

/// <summary>
/// Routes of an application: the text a link names and the screen behind it.
/// </summary>
/// <remarks>
/// The registration generator writes the table of the assembly from <c>[Route]</c> attributes, so the lookup is a
/// <c>switch</c> over string literals — no reflection and no scan at startup. An application without routes gets
/// the table that knows none, which is why the navigation service never asks whether one was registered.
/// </remarks>
public interface IRouteTable
{
    /// <summary>Finds the screen registered under <paramref name="route"/>.</summary>
    /// <param name="route">Route text, compared exactly.</param>
    /// <param name="viewModelType">Screen behind the route, valid only when the method returns <c>true</c>.</param>
    /// <returns><c>true</c> when the route is known.</returns>
    bool TryResolve(
      string route,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewModelType);
}
