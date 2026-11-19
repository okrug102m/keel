using System.Diagnostics.CodeAnalysis;
using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// Table of an assembly that declares no <c>[Route]</c>: the navigation service asks it and learns that there is
/// nothing to resolve, instead of requiring every application to register a table.
/// </summary>
internal sealed class NoRoutes : IRouteTable, IKeelDefault
{
    public static readonly NoRoutes Instance = new();

    private NoRoutes()
    {
    }

    public bool TryResolve(
      string route,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewModelType)
    {
        viewModelType = null!;

        return false;
    }
}
