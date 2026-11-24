namespace Keel.Models.Sharing;

/// <summary>
/// What an application hands to the share action: some text, a title, a link, a file, or any combination of
/// them.
/// </summary>
/// <remarks>
/// A request without text, link and file shares nothing, so the constructor refuses it: a share button that
/// opens an empty dialog is a defect the platform cannot report. The title is the subject some targets show and
/// the label of the share sheet on Android.
/// </remarks>
public sealed record ShareRequest
{
    /// <summary>Creates a request with at least one part: text, link or file.</summary>
    /// <param name="text">Body of the message; <c>null</c> when the request carries only a link or a file.</param>
    /// <param name="title">Subject of the message and label of the share sheet; <c>null</c> leaves it to the platform.</param>
    /// <param name="link">Address a target may open; <c>null</c> when there is none.</param>
    /// <param name="file">File to hand over; <c>null</c> when the request is text only.</param>
    /// <exception cref="ArgumentException">Text, link and file are all absent.</exception>
    public ShareRequest(string? text = null, string? title = null, Uri? link = null, ShareFile? file = null)
    {
        if (string.IsNullOrWhiteSpace(text) && link is null && file is null)
        {
            throw new ArgumentException(
              "A share request needs text, a link or a file.",
              nameof(text));
        }

        Text = text;
        Title = title;
        Link = link;
        File = file;
    }

    /// <summary>Body of the message, or <c>null</c>.</summary>
    public string? Text { get; }

    /// <summary>Subject of the message and label of the share sheet, or <c>null</c>.</summary>
    public string? Title { get; }

    /// <summary>Address a target may open, or <c>null</c>.</summary>
    public Uri? Link { get; }

    /// <summary>File to hand over, or <c>null</c>.</summary>
    public ShareFile? File { get; }
}
