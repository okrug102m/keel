


namespace Keel.Services.Background;

/// <summary>
/// The link between the session object the application holds and the service instance the system creates:
/// they are different objects, and only this class lets one reach the other.
/// </summary>
/// <remarks>
/// One process has one session and one service: a second activity replaces the first rather than adding a
/// second session. The state itself lives in the session; the service only reports a stop and accepts a stop.
/// </remarks>
internal static class AndroidBackgroundSessionBridge
{
    private static readonly object Gate = new();

    // The session owns the activity that created it; a strong static field would keep that activity alive for
    // the whole process. The service is a system object and removes itself in OnDestroy.
    private static WeakReference<AndroidBackgroundSession>? _session;
    private static KeelBackgroundService? _service;

    public static void AttachSession(AndroidBackgroundSession session)
    {
        lock (Gate)
        {
            _session = new WeakReference<AndroidBackgroundSession>(session);
        }
    }

    public static void AttachService(KeelBackgroundService service)
    {
        lock (Gate)
        {
            _service = service;
        }
    }

    public static void DetachService(KeelBackgroundService service)
    {
        lock (Gate)
        {
            if (ReferenceEquals(_service, service))
            {
                _service = null;
            }
        }
    }

    public static bool StopService()
    {
        KeelBackgroundService? service;

        lock (Gate)
        {
            service = _service;
        }

        if (service is null)
        {
            return false;
        }

        service.StopFromSession();

        return true;
    }

    public static void ReportStopped(BackgroundSessionStopReason reason, string? message)
    {
        AndroidBackgroundSession? session;

        lock (Gate)
        {
            session = _session is { } reference && reference.TryGetTarget(out var target) ? target : null;
        }

        session?.HandleSystemStop(reason, message);
    }
}
