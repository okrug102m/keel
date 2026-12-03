namespace Keel.Abstractions.Modules;

/// <summary>
/// A unit of screens, fragments and services an application adds with one call. A module does not know the
/// host: it only configures its own registrations through <see cref="IKeelModuleBuilder"/>.
/// </summary>
public interface IKeelModule
{
    /// <summary>Registers the screens, fragments and services of the module.</summary>
    /// <param name="builder">Builder of the module.</param>
    void Configure(IKeelModuleBuilder builder);
}
