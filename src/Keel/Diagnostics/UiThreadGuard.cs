using System.Diagnostics;


namespace Keel.Diagnostics;

/// <summary>
/// Reports a change notification raised outside the UI thread — the class of bug that works on the desktop and
/// fails on a device, where the failure arrives as a random crash instead of a diagnosis.
/// </summary>
/// <remarks>
/// <para>
/// The guard is off until the application turns it on, which is what a debug build does. A violation is reported
/// once per member, through <see cref="Keel.Runtime.KeelRuntime.UnhandledError"/> when the application installed one and
/// through <c>Trace</c> otherwise; it never throws, because the thread that changed the value is not a
/// good place to end a process.
/// </para>
/// <para>
/// The core does not know what a UI thread is: the view layer assigns <c>IsUiThread</c> once and the guard
/// asks it.
/// </para>
/// </remarks>
public static class UiThreadGuard
{
    // A member name is normally finite, but generated or dynamic code can create names without a bound.
    private const int MaxReported = 1024;

    private static readonly HashSet<string> Reported = new(StringComparer.Ordinal);
    private static readonly Lock Gate = new();

    /// <summary>Whether a change notification outside the UI thread is reported.</summary>
    public static bool Enabled { get; set; }

    /// <summary>
    /// Answers whether the calling thread is the UI thread; assigned by the view layer, which is the only place
    /// that knows. <c>null</c> means nobody can answer, and then nothing is reported.
    /// </summary>
    public static Func<bool>? IsUiThread { get; set; }

    /// <summary>Checks that the caller is on the UI thread and reports the first violation of each member.</summary>
    /// <param name="member">Member whose notification is being raised.</param>
    public static void Verify(string? member)
    {
        if (!Enabled || IsUiThread is not { } isUiThread || isUiThread())
        {
            return;
        }

        var key = member ?? string.Empty;

        lock (Gate)
        {
            if (Reported.Count >= MaxReported)
            {
                Reported.Clear();
            }

            if (!Reported.Add(key))
            {
                return;
            }
        }

        Report(new InvalidOperationException(
          $"The change notification of '{key}' was raised outside the UI thread; marshal it through IUiDispatcher."));
    }

    /// <summary>
    /// Forgets the members reported so far, so a test that reuses a name sees its own violation again.
    /// </summary>
    public static void Reset()
    {
        lock (Gate)
        {
            Reported.Clear();
        }
    }

    private static void Report(Exception violation)
    {
        if (KeelRuntime.UnhandledError is { } receiver)
        {
            try
            {
                receiver(violation);
            }
            catch (Exception receiverFailure)
            {
                // The guard promises not to throw on the changing thread. A reporting hook is application
                // code too, so its failure is traced instead of replacing the original diagnosis.
                Trace.TraceError($"The UnhandledError receiver failed: {receiverFailure}");
            }

            return;
        }

        Trace.TraceError(violation.Message);
    }
}
