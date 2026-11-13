using Microsoft.Extensions.DependencyInjection;

namespace Keel.Abstractions;

/// <summary>
/// Registers the view models and fragments of one assembly. The Keel generator writes the implementation at
/// compile time, so the composition root does not have to look for the types by reflection.
/// </summary>
/// <remarks>
/// <see cref="Extensions.ServiceCollectionExtensions.AddKeel(IServiceCollection, System.Reflection.Assembly[])"/>
/// stays for the assemblies the compiler cannot see: plugins loaded at run time. An application names the
/// generated registration once, in the base class of its <c>App</c>.
/// </remarks>
public interface IKeelRegistration
{
    /// <summary>
    /// Registers the types of the assembly and returns the ones a view can be drawn for.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <returns>Types the data templates are built from.</returns>
    IReadOnlyList<Type> Register(IServiceCollection services);
}
