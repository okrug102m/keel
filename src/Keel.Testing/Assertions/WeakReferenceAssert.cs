namespace Keel.Testing.Assertions;

/// <summary>
/// Assertions about what an object keeps alive, which is how a view that forgets to unsubscribe is found before
/// a user reports that a screen never goes away.
/// </summary>
/// <remarks>
/// The usage is a weak reference taken where the last strong one is dropped:
/// <code>
/// var reference = new WeakReference(control);
/// window.Close();
/// WeakReferenceAssert.AssertCollected(reference);
/// </code>
/// A test that still holds the object in a local keeps it alive, so the local is dropped or the reference is
/// taken inside a helper method.
/// </remarks>
public static class WeakReferenceAssert
{
    private const int Attempts = 5;

    /// <summary>Fails when something still keeps <paramref name="reference"/> alive.</summary>
    /// <param name="reference">Reference to the object the test has let go of.</param>
    /// <param name="because">What the test expected to release it.</param>
    public static void AssertCollected(WeakReference reference, string? because = null)
    {
        ArgumentNullException.ThrowIfNull(reference);

        if (WaitForCollection(reference))
        {
            return;
        }

        throw new InvalidOperationException(
          because is null
            ? "The object is still alive after the last strong reference was dropped."
            : $"The object is still alive {because}.");
    }

    /// <summary>Fails when <paramref name="reference"/> points at nothing.</summary>
    /// <param name="reference">Reference to the object that has to be alive.</param>
    /// <param name="because">What the test expected to keep it.</param>
    public static void AssertAlive(WeakReference reference, string? because = null)
    {
        ArgumentNullException.ThrowIfNull(reference);

        if (reference.IsAlive)
        {
            return;
        }

        throw new InvalidOperationException(
          because is null ? "The object was collected." : $"The object was collected {because}.");
    }

    private static bool WaitForCollection(WeakReference reference)
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            if (!reference.IsAlive)
            {
                return true;
            }
        }

        return false;
    }
}
