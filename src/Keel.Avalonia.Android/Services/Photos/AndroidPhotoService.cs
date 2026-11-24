using Android.Content;
using Android.Content.PM;
using Android.Provider;

using Keel.Models.Photos;

using Keel.Services.Sharing;
using Keel.Services.Storage;

namespace Keel.Services.Photos;

/// <summary>
/// <see cref="IPhotoService"/> of the Android head: <see cref="MediaStore.ActionImageCapture"/> writes the
/// picture into the cache of the application through a <c>FileProvider</c>, and the activity forwards the result
/// to <see cref="HandleResult"/>.
/// </summary>
/// <remarks>
/// <para>
/// The camera application is a separate activity, so the answer arrives after the call starts and the call
/// waits for it. <see cref="HandleResult"/> is what <c>OnActivityResult</c> calls, exactly like
/// <see cref="AndroidPermissionService.HandleResult"/> does for the permission dialog, and the request codes
/// live in a range of their own: 0x4C00–0x4C3F against 0x4B60–0x4BFF of the permission service.
/// </para>
/// <para>
/// The manifest declares the provider and the activity forwards the result; README has both fragments. A
/// device whose manifest lacks the camera query is a device without the capture action, and
/// <see cref="IsSupported"/> says so instead of showing a button that would not open.
/// </para>
/// </remarks>
public sealed class AndroidPhotoService : PhotoServiceBase, IKeelDefault
{
    // The permission service owns 0x4B60–0x4BFF and the notification service owns 0x4B4C; this range cannot
    // collide with either, so one activity forwards every result without one service reading the answer of
    // another.
    private const int FirstRequestCode = 0x4C00;
    private const int LastRequestCode = 0x4C3F;

    internal const string PhotoFolder = "photos";

    private readonly Activity _activity;
    private readonly string _authority;
    private readonly object _gate = new();
    private readonly Dictionary<int, TaskCompletionSource<bool>> _pending = [];
    private int _nextCode = FirstRequestCode;

    /// <summary>Creates the service over the activity that starts the camera.</summary>
    /// <param name="activity">Running activity of the application.</param>
    /// <param name="authority">
    /// Authority of the <c>FileProvider</c> the application declares; <c>null</c> takes
    /// <c>{package}.keel.files</c>.
    /// </param>
    public AndroidPhotoService(Activity activity, string? authority = null)
    {
        ArgumentNullException.ThrowIfNull(activity);

        _activity = activity;
        _authority = string.IsNullOrWhiteSpace(authority)
          ? activity.PackageName + AndroidShareService.DefaultAuthoritySuffix
          : authority;
    }

    /// <inheritdoc />
    public override bool IsSupported => HasCamera();

    /// <summary>
    /// Reports the answer of the camera; the activity calls it from <c>OnActivityResult</c>.
    /// </summary>
    /// <param name="requestCode">Code the capture was started with.</param>
    /// <param name="resultCode">Whether the user took the picture.</param>
    /// <param name="data">Intent of the camera; usually empty, because the picture went to the output file.</param>
    /// <returns><c>true</c> when the result belonged to this service; <c>false</c> leaves it to the others.</returns>
    public bool HandleResult(int requestCode, Result resultCode, Intent? data)
    {
        TaskCompletionSource<bool>? pending;

        lock (_gate)
        {
            if (!_pending.Remove(requestCode, out pending))
            {
                return false;
            }
        }

        pending.TrySetResult(resultCode == Result.Ok);

        return true;
    }

    /// <inheritdoc />
    protected override async Task<PhotoResult?> TakePhotoCoreAsync(CancellationToken cancellationToken)
    {
        var folder = AndroidKeelFiles.FolderPath(_activity, PhotoFolder);
        Directory.CreateDirectory(folder);

        var path = Path.Combine(folder, $"photo-{Guid.NewGuid():N}.jpg");
        var uri = AndroidKeelFiles.UriFor(_authority, PhotoFolder, Path.GetFileName(path));

        int code;
        TaskCompletionSource<bool> answer;

        lock (_gate)
        {
            code = _nextCode;
            _nextCode = _nextCode >= LastRequestCode ? FirstRequestCode : _nextCode + 1;
            answer = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            _pending[code] = answer;
        }

        try
        {
            using var intent = new Intent(MediaStore.ActionImageCapture);

            intent.PutExtra(MediaStore.ExtraOutput, uri);
            intent.AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.GrantWriteUriPermission);

            _activity.StartActivityForResult(intent, code);

            if (!await answer.Task.WaitAsync(cancellationToken).ConfigureAwait(true))
            {
                return null;
            }

            var bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(true);

            return new PhotoResult(bytes, "image/jpeg");
        }
        finally
        {
            lock (_gate)
            {
                _pending.Remove(code);
            }

            TryDelete(path);
        }
    }

    private bool HasCamera()
    {
        try
        {
            var manager = _activity.PackageManager;

            if (manager?.HasSystemFeature(PackageManager.FeatureCameraAny) != true)
            {
                return false;
            }

            using var intent = new Intent(MediaStore.ActionImageCapture);

            return manager.ResolveActivity(intent, PackageInfoFlags.MatchDefaultOnly) is not null;
        }
        catch (Exception)
        {
            // A package manager that refuses the query is a head without a capture action, not a crash on start.
            return false;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Temp cleanup: a file another process still holds is left to the system, not reported as a
            // failure of the capture operation that already ended.
        }
        catch (UnauthorizedAccessException)
        {
            // Same cleanup path: the app may not own the stale file after a restore or a permission change.
        }
    }
}
