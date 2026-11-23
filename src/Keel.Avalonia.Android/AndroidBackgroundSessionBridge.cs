using Keel.Abstractions;

using Keel.Models;

namespace Keel.Services;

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
    private static AndroidBackgroundSession? _session;
    private static KeelBackgroundService? _service;

    public static void AttachSession(AndroidBackgroundSession session)
    {
        lock (Gate)
        {
            _session = session;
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
            session = _session;
        }

        session?.HandleSystemStop(reason, message);
    }
}
