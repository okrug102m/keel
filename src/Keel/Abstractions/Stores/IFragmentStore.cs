namespace Keel.Abstractions.Stores;

/// <summary>
/// Owns every fragment of a scope and destroys each instance exactly once when the scope ends.
/// Clients read fragments through <see cref="Keel.Abstractions.Models.ITypedFragments"/> or <see cref="Keel.Abstractions.Views.IFragmentSlots"/>;
/// the store itself only tells what is alive and takes the instances down.
/// </summary>
public interface IFragmentStore : IDisposable
{
    /// <summary>
    /// Live fragments of both stores, in creation order.
    /// </summary>
    IReadOnlyCollection<IFragment> Instances { get; }
}
