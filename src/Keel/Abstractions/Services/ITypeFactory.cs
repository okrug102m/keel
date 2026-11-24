using System.Diagnostics.CodeAnalysis;


namespace Keel.Abstractions.Services;

/// <summary>
/// Creates a framework object of a type known at run time. The container is passed explicitly because a
/// route, a dialog name or a fragment key resolves the type after the scope already exists.
/// </summary>
public interface ITypeFactory
{
    /// <summary>
    /// Returns the registered instance when the container has one, otherwise builds it with its constructor
    /// and <paramref name="arguments"/>.
    /// </summary>
    /// <param name="type">Concrete type to create.</param>
    /// <param name="services">Scope the dependencies come from.</param>
    /// <param name="arguments">Extra constructor arguments for a type the container does not register.</param>
    object Create(
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type type,
      IServiceProvider services,
      params object?[] arguments);
}
