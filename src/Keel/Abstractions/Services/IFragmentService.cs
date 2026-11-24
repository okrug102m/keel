namespace Keel.Abstractions.Services;

/// <summary>
/// Single entry point to the fragments of a scope. A view model takes one dependency and reaches
/// both paths through <see cref="TypeFragment"/> and <see cref="KeyFragment"/>.
/// </summary>
public interface IFragmentService : IDisposable
{
    /// <summary>
    /// Fragments identified by their type: one instance per type per scope.
    /// </summary>
    ITypedFragments TypeFragment { get; }

    /// <summary>
    /// Fragments identified by a key: named slots that any code fills and replaces.
    /// </summary>
    IFragmentSlots KeyFragment { get; }

    /// <summary>
    /// Pauses every live fragment. The navigation service calls it when the screen is covered by
    /// another one, so parts stop their timers and subscriptions with the screen.
    /// </summary>
    void PauseAll();

    /// <summary>
    /// Resumes every live fragment when its screen comes back.
    /// </summary>
    void ResumeAll();
}
