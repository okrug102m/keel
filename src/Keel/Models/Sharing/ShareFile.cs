namespace Keel.Models.Sharing;

/// <summary>
/// A file of the application handed to another one: the bytes, the name the other application sees and the
/// type the platform uses to decide who can open it.
/// </summary>
/// <remarks>
/// The bytes are copied out of the application, so the file does not have to exist in a folder the platform can
/// see. A phone writes them into its own cache and exposes a content URI; a page builds a <c>File</c> of the
/// bytes. Nothing here belongs to a platform.
/// </remarks>
/// <param name="Name">File name, with an extension the receiving application expects.</param>
/// <param name="ContentType">MIME type, for example <c>image/jpeg</c> or <c>text/csv</c>.</param>
/// <param name="Bytes">Content of the file.</param>
public sealed record ShareFile(string Name, string ContentType, ReadOnlyMemory<byte> Bytes);
