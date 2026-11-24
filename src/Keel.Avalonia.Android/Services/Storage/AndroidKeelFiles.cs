using System.Text;


namespace Keel.Services.Storage;

/// <summary>
/// The folder and the content address the Android head uses for the files it hands to another application: one
/// shared with the manifest of the application, so the authority of the <c>FileProvider</c> is written once.
/// </summary>
/// <remarks>
/// A library cannot add a provider to the manifest, so the application declares
/// <c>androidx.core.content.FileProvider</c> with the authority below and a <c>file_paths.xml</c> that maps the
/// same cache folder. The address built here is what that provider opens.
/// </remarks>
internal static class AndroidKeelFiles
{
    internal const string Folder = "keel";

    internal static string FolderPath(Activity activity, string kind) =>
      Path.Combine(activity.CacheDir!.AbsolutePath!, Folder, kind);

    internal static global::Android.Net.Uri UriFor(string authority, string kind, string name)
    {
        var encoded = global::Android.Net.Uri.Encode(name);

        return global::Android.Net.Uri.Parse($"content://{authority}/{Folder}/{kind}/{encoded}")!;
    }

    internal static string SafeName(string? name, string fallback)
    {
        var candidate = Path.GetFileName(string.IsNullOrWhiteSpace(name) ? fallback : name);

        if (string.IsNullOrEmpty(candidate))
        {
            candidate = fallback;
        }

        var builder = new StringBuilder(candidate.Length);

        foreach (var symbol in candidate)
        {
            builder.Append(Path.GetInvalidFileNameChars().Contains(symbol) || symbol == '/' || symbol == '\\'
              ? '_'
              : symbol);
        }

        return builder.ToString();
    }
}
