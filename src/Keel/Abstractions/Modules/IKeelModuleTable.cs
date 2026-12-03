using System.Diagnostics.CodeAnalysis;

namespace Keel.Abstractions.Modules;

/// <summary>
/// Modules declared with <see cref="KeelModuleAttribute"/>, the name to their type. The table is generated at
/// compile time, so a module is found without scanning the assembly.
/// </summary>
public interface IKeelModuleTable
{
    /// <summary>Names of the modules, in declaration order.</summary>
    IReadOnlyList<string> Names { get; }

    /// <summary>Finds the module behind <paramref name="name"/>.</summary>
    /// <param name="name">Name from <see cref="KeelModuleAttribute"/>.</param>
    /// <param name="moduleType">Module type, valid only when the method returns <c>true</c>.</param>
    /// <returns><c>true</c> when the name is known.</returns>
    bool TryResolve(
      string name,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] out Type moduleType);
}
