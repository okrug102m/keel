using System.Diagnostics.CodeAnalysis;
using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// Table of an assembly that declares no <c>[Dialog]</c>: the service asks it and learns that there is nothing
/// to show, instead of requiring every application to register a table.
/// </summary>
internal sealed class NoDialogs : IDialogTable, IKeelDefault
{
    public static readonly NoDialogs Instance = new();

    private NoDialogs()
    {
    }

    public bool TryResolve(
      string route,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type dialogType)
    {
        dialogType = null!;

        return false;
    }
}
