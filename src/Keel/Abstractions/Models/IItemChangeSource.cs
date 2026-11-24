namespace Keel.Abstractions.Models;

/// <summary>
/// Collection that also reports a change of the items it holds, not only a change of its own content. The
/// framework subscribes to it for <c>[DependsOn]</c>, so a member computed over the state of the rows — a
/// selected count, a summary, an enabled command — follows an item's own property.
/// </summary>
/// <remarks>
/// <see cref="Collections.ObservableRangeCollection{T}"/> implements it and starts watching its items only
/// while someone listens, so a collection used as a plain item source pays nothing. One level deep: an item
/// that holds another collection is not followed. Notifications arrive on the thread that changed the item,
/// like every other notification in the framework.
/// </remarks>
public interface IItemChangeSource
{
    /// <summary>
    /// Raised after a property of one of the items changed; the event arguments carry no detail, because the
    /// dependent member recomputes itself from the collection.
    /// </summary>
    event EventHandler? ItemChanged;
}
