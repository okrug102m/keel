using System.Runtime.InteropServices.JavaScript;


namespace Keel.Web.Features;

/// <summary>
/// What the page can do, read from the synchronous proxy of <c>globalThis</c> before the module of the bridge is
/// imported.
/// </summary>
/// <remarks>
/// The capability set is built while the container is built, which is earlier than the first asynchronous import
/// of the bridge. <see cref="JSHost.GlobalThis"/> is the one proxy available then, and the questions are simple
/// property checks: a secure context, <c>navigator.share</c> and a document with a file input. A host that is not
/// a browser, or a page that throws on the check, answers <c>false</c>.
/// </remarks>
internal static class WebFeatures
{
    /// <summary>
    /// Whether the page has the share action: a secure context, because the browser refuses
    /// <c>navigator.share</c> outside one, and the function itself. The user gesture is a property of the call,
    /// not of the page, so no static answer can promise it.
    /// </summary>
    internal static bool CanShare => Probe(static global =>
      global.GetPropertyAsBoolean("isSecureContext") && HasNavigatorMember(global, "share"));

    /// <summary>Whether the page has a document and a file reader behind the camera input.</summary>
    internal static bool CanTakePhoto => Probe(static global =>
    {
        using var document = global.GetPropertyAsJSObject("document");

        return document is not null && global.HasProperty("FileReader");
    });

    private static bool HasNavigatorMember(JSObject global, string member)
    {
        using var navigator = global.GetPropertyAsJSObject("navigator");

        return navigator is not null && navigator.HasProperty(member);
    }

    private static bool Probe(Func<JSObject, bool> check)
    {
        if (!OperatingSystem.IsBrowser())
        {
            return false;
        }

        try
        {
            return check(JSHost.GlobalThis);
        }
        catch (Exception)
        {
            // A host without the global proxy or a property of an unexpected type has no such feature.
            return false;
        }
    }
}
