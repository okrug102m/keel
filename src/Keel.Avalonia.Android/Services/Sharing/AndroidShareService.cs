using Android.Content;

using Keel.Models.Sharing;

using Keel.Services.Storage;

namespace Keel.Services.Sharing;

/// <summary>
/// <see cref="IShareService"/> of the Android head: <see cref="Intent.ActionSend"/> with the text of the message
/// and, for a file, the content URI a <c>FileProvider</c> of the application exposes.
/// </summary>
/// <remarks>
/// <para>
/// The application declares the provider, because a library cannot add a manifest entry; the head only builds the
/// address and passes it to the chooser. The default authority is <c>{package}.keel.files</c> and the default
/// folder is <c>keel</c> in the cache of the application, so the manifest fragment of README is enough.
/// </para>
/// <para>
/// Android gives no reliable answer after the chooser closes: a target that returns nothing and a user who
/// pressed back both end the same way. The call therefore reports <see cref="ShareResult.Shared"/> once the
/// chooser is on screen and <see cref="ShareResult.Declined"/> when no activity accepted it.
/// </para>
/// </remarks>
public sealed class AndroidShareService : ShareServiceBase, IKeelDefault
{
    /// <summary>Suffix the default authority adds to the package name.</summary>
    public const string DefaultAuthoritySuffix = ".keel.files";

    internal const string SharedFolder = "shared";

    private readonly Activity _activity;
    private readonly string _authority;

    /// <summary>Creates the service over the activity that shows the chooser.</summary>
    /// <param name="activity">Running activity of the application.</param>
    /// <param name="authority">
    /// Authority of the <c>FileProvider</c> the application declares; <c>null</c> takes
    /// <c>{package}.keel.files</c>.
    /// </param>
    public AndroidShareService(Activity activity, string? authority = null)
    {
        ArgumentNullException.ThrowIfNull(activity);

        _activity = activity;
        _authority = string.IsNullOrWhiteSpace(authority)
          ? activity.PackageName + DefaultAuthoritySuffix
          : authority;
    }

    /// <inheritdoc />
    public override bool IsSupported => true;

    /// <inheritdoc />
    protected override async Task<ShareResult> ShareCoreAsync(
      ShareRequest request,
      CancellationToken cancellationToken)
    {
        var intent = new Intent(Intent.ActionSend);

        if (request.File is { } file)
        {
            var uri = await ExposeFileAsync(file, cancellationToken).ConfigureAwait(true);

            intent.SetType(file.ContentType);
            intent.PutExtra(Intent.ExtraStream, uri);
            intent.AddFlags(ActivityFlags.GrantReadUriPermission);
        }
        else
        {
            intent.SetType("text/plain");
        }

        var text = ComposeText(request);

        if (!string.IsNullOrEmpty(text))
        {
            intent.PutExtra(Intent.ExtraText, text);
        }

        if (!string.IsNullOrWhiteSpace(request.Title))
        {
            intent.PutExtra(Intent.ExtraSubject, request.Title);
        }

        using var chooser = Intent.CreateChooser(intent, request.Title);

        if (chooser is null)
        {
            return ShareResult.Declined;
        }

        chooser.AddFlags(ActivityFlags.GrantReadUriPermission);
        _activity.StartActivity(chooser);

        return ShareResult.Shared;
    }

    private static string? ComposeText(ShareRequest request)
    {
        var link = request.Link?.ToString();

        if (string.IsNullOrEmpty(request.Text))
        {
            return link;
        }

        return string.IsNullOrEmpty(link) ? request.Text : $"{request.Text}{Environment.NewLine}{link}";
    }

    private async Task<global::Android.Net.Uri> ExposeFileAsync(ShareFile file, CancellationToken cancellationToken)
    {
        var folder = AndroidKeelFiles.FolderPath(_activity, SharedFolder);
        Directory.CreateDirectory(folder);

        var path = Path.Combine(folder, AndroidKeelFiles.SafeName(file.Name, "shared"));

        await File.WriteAllBytesAsync(path, file.Bytes.ToArray(), cancellationToken).ConfigureAwait(true);

        return AndroidKeelFiles.UriFor(_authority, SharedFolder, Path.GetFileName(path));
    }
}
