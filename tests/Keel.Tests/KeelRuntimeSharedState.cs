namespace Keel.Tests;

/// <summary>
/// The tests that swap <see cref="KeelRuntime"/> and <see cref="Keel.Diagnostics.UiThreadGuard"/> settings. Those
/// are static, so the collection runs alone: a test that turns the guard on would otherwise report the property
/// changes of every other collection running beside it, and a test with its own clock would otherwise answer with
/// someone else's.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class KeelRuntimeSharedState
{
    /// <summary>The name every class of the collection passes to <see cref="CollectionAttribute"/>.</summary>
    public const string Name = "KeelRuntime";
}
