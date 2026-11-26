using System.Diagnostics.CodeAnalysis;

namespace Keel.Services.Composition;

/// <summary>
/// Table of an assembly that declares no <c>[View]</c>: the factory asks it and learns that there is nothing to
/// resolve instead of requiring every application to register a table.
/// </summary>
internal sealed class NoViews : IViewTable, IKeelDefault
{
    public static readonly NoViews Instance = new();

    private NoViews()
    {
    }

    public bool TryResolve(
      Type viewModelType,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType)
    {
        viewType = null!;

        return false;
    }
}
