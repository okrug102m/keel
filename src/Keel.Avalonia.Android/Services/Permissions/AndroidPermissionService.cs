using Android.Content.PM;
using Keel.Abstractions.Services;
using Capability = Keel.Models.Platform.Capability;

using Keel.Models.Permissions;
using Keel.Models.Platform;


namespace Keel.Services.Permissions;

/// <summary>
/// <see cref="IPermissionService"/> of the Android head: the runtime permissions of the microphone, the camera
/// and, since Android 13, the notification, with the refusal the system remembers reported as
/// <see cref="PermissionResult.PermanentlyDenied"/>.
/// </summary>
/// <remarks>
/// <para>
/// The answer of the system dialog arrives at the activity, not at the call, so the head forwards it:
/// <see cref="HandleResult"/> is what <c>OnRequestPermissionsResult</c> calls, exactly like
/// <see cref="AndroidNotificationService.OnPermissionResult"/> does for the notification port. Until then the
/// call waits; a cancellation stops the wait and the late answer is dropped.
/// </para>
/// <para>
/// Whether a refusal can be retried is the question <c>ShouldShowRequestPermissionRationale</c> answers: after a
/// denial it is true, and the next <see cref="RequestAsync(Capability, CancellationToken)"/> shows the dialog
/// again; after the system remembers a refusal it is false, and the service reports
/// <see cref="PermissionResult.PermanentlyDenied"/> without a dialog the user cannot answer. A permission the
/// process already asked for stays in that set, so a second call never pretends to ask when the system would
/// not show anything; after a restart the set is empty again, and the same answer is reached by one more call
/// the system answers at once.
/// </para>
/// <para>
/// A capability of the framework without a runtime permission — a link, the clipboard, a picked file — is
/// <see cref="PermissionResult.Granted"/>: the system gates nothing, and a screen should not show a refusal that
/// does not exist. The manifest still has to declare <c>RECORD_AUDIO</c> and <c>CAMERA</c>, and
/// <c>POST_NOTIFICATIONS</c> for Android 13 and newer.
/// </para>
/// </remarks>
public sealed class AndroidPermissionService : IPermissionService, IKeelDefault
{
    // The notification port owns 0x4B4C; the range below cannot collide with it, so one activity can forward
    // every result to both services without either reading the answer of the other.
    private const int FirstRequestCode = 0x4B60;
    private const int LastRequestCode = 0x4BFF;

    private readonly Activity _activity;
    private readonly object _gate = new();
    private readonly Dictionary<int, PendingRequest> _pending = [];
    private readonly HashSet<string> _asked = new(StringComparer.Ordinal);
    private int _nextCode = FirstRequestCode;

    /// <summary>
    /// Creates the service over the activity the system shows the dialog for.
    /// </summary>
    /// <param name="activity">Running activity of the application.</param>
    public AndroidPermissionService(Activity activity)
    {
        ArgumentNullException.ThrowIfNull(activity);

        _activity = activity;
    }

    /// <inheritdoc />
    public async Task<PermissionResult> RequestAsync(
      Capability capability,
      CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (capability == Capability.None)
        {
            return PermissionResult.Granted;
        }

        List<string> missing = [];
        var result = PermissionResult.Granted;

        foreach (var single in PermissionResults.Split(capability))
        {
            if (PermissionOf(single) is not { } permission || IsGranted(permission))
            {
                continue;
            }

            if (WasRefusedForGood(permission))
            {
                return PermissionResult.PermanentlyDenied;
            }

            missing.Add(permission);
        }

        if (missing.Count == 0)
        {
            return result;
        }

        var permissions = missing.ToArray();
        var answers = await AskAsync(permissions, cancellationToken).ConfigureAwait(true);

        for (var index = 0; index < permissions.Length; index++)
        {
            var granted = index < answers.Length && answers[index];
            var canAskAgain = granted || _activity.ShouldShowRequestPermissionRationale(permissions[index]);

            result = PermissionResults.Combine(result, PermissionResults.FromAnswer(granted, canAskAgain));
        }

        return result;
    }

    /// <summary>
    /// Reports the answers of the system dialog; the activity calls it from <c>OnRequestPermissionsResult</c>.
    /// </summary>
    /// <param name="requestCode">Code the request was made with.</param>
    /// <param name="grantResults">One answer per requested permission, in the order they were asked for.</param>
    /// <returns><c>true</c> when the request belonged to this service; <c>false</c> leaves it to the others.</returns>
    public bool HandleResult(int requestCode, Permission[]? grantResults)
    {
        lock (_gate)
        {
            if (!_pending.Remove(requestCode, out var request))
            {
                return false;
            }

            var answers = new bool[request.Permissions.Length];

            if (grantResults is not null)
            {
                for (var index = 0; index < answers.Length && index < grantResults.Length; index++)
                {
                    answers[index] = grantResults[index] == Permission.Granted;
                }
            }

            request.Answer.TrySetResult(answers);
        }

        return true;
    }

    private static string? PermissionOf(Capability capability)
    {
        if (capability == Capability.Microphone)
        {
            return global::Android.Manifest.Permission.RecordAudio;
        }

        if (capability == Capability.Camera)
        {
            return global::Android.Manifest.Permission.Camera;
        }

        if (capability == Capability.Notifications && OperatingSystem.IsAndroidVersionAtLeast(33))
        {
            return global::Android.Manifest.Permission.PostNotifications;
        }

        return null;
    }

    private bool IsGranted(string permission) =>
      _activity.CheckSelfPermission(permission) == Permission.Granted;

    private bool WasRefusedForGood(string permission)
    {
        lock (_gate)
        {
            if (!_asked.Contains(permission))
            {
                // Never asked: the system shows the dialog even when the rationale is false.
                return false;
            }
        }

        return !_activity.ShouldShowRequestPermissionRationale(permission);
    }

    private Task<bool[]> AskAsync(string[] permissions, CancellationToken cancellationToken)
    {
        int code;
        PendingRequest request;

        lock (_gate)
        {
            code = _nextCode;

            if (_nextCode >= LastRequestCode)
            {
                _nextCode = FirstRequestCode;
            }
            else
            {
                _nextCode++;
            }

            request = new PendingRequest(
              permissions,
              new TaskCompletionSource<bool[]>(TaskCreationOptions.RunContinuationsAsynchronously));
            _pending[code] = request;

            foreach (var permission in permissions)
            {
                _asked.Add(permission);
            }
        }

        _activity.RequestPermissions(permissions, code);

        return WaitAsync(code, request.Answer.Task, cancellationToken);
    }

    private async Task<bool[]> WaitAsync(int code, Task<bool[]> answer, CancellationToken cancellationToken)
    {
        try
        {
            return await answer.WaitAsync(cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            lock (_gate)
            {
                _pending.Remove(code);
            }
        }
    }

    /// <summary>
    /// One request the system is answering: the permissions it was made with and the task the caller waits on.
    /// </summary>
    private sealed record PendingRequest(string[] Permissions, TaskCompletionSource<bool[]> Answer);
}
