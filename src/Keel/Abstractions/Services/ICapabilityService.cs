
namespace Keel.Abstractions.Services;

/// <summary>
/// Declares what the running application can do; a platform head implements it once and a screen reads it
/// instead of asking the operating system.
/// </summary>
public interface ICapabilityService
{
    /// <summary>What this build of the application can do.</summary>
    Capability Supported { get; }

    /// <summary>Whether every flag of <paramref name="capability"/> is part of <see cref="Supported"/>.</summary>
    /// <param name="capability">Feature a screen needs; <see cref="Keel.Models.Platform.Capability.None"/> is always available.</param>
    /// <returns><c>true</c> when the application can do all of it.</returns>
    bool IsAvailable(Capability capability) => (Supported & capability) == capability;
}
