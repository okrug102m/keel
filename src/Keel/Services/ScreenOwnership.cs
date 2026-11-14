using System.Runtime.CompilerServices;
using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// Owner of a screen instance: one screen cannot get two lifecycles from two stacks or caches.
/// </summary>
/// <remarks>
/// The key is weak, so the table does not keep a screen alive, and the value says which stack owns it.
/// The table is process-wide: a nested stack is a separate <see cref="NavigationService"/>, and the check
/// has to see the owners of both.
/// </remarks>
internal static class ScreenOwnership
{
    private static readonly ConditionalWeakTable<IViewModel, object> Owners = new();
    private static readonly object Gate = new();

    /// <summary>
    /// Records the owner of the screen.
    /// </summary>
    /// <returns><c>false</c> when the screen already belongs to another owner.</returns>
    public static bool TryClaim(IViewModel viewModel, object owner)
    {
        lock (Gate)
        {
            if (Owners.TryGetValue(viewModel, out var current) && !ReferenceEquals(current, owner))
            {
                return false;
            }

            Owners.AddOrUpdate(viewModel, owner);
            return true;
        }
    }

    /// <summary>
    /// Releases the entry; the screen may go to another stack again.
    /// </summary>
    public static void Release(IViewModel viewModel)
    {
        lock (Gate)
        {
            Owners.Remove(viewModel);
        }
    }
}
