
namespace Keel.Runtime;

/// <summary>
/// Marks an implementation Keel registers itself: a stub of the core, a default of a platform head or a no-op
/// that keeps a port present.
/// </summary>
/// <remarks>
/// <para>
/// The marker declares the intent of the type; the policy itself reads the tag a head puts on the descriptor
/// with <c>KeelDefaults.ReplaceKeelDefault</c> or <c>KeelDefaults.ForceKeelDefault</c>, because a descriptor of
/// a factory has no
/// implementation type to inspect. A registration of the application — made before or after the call to
/// <c>AddKeel*</c> — is never tagged, so it stays and answers; when the application registers more than one,
/// the ordinary rules of the container decide, which means the last one wins.
/// </para>
/// <para>
/// The interface is internal: an application cannot claim the marker by accident, and a type outside Keel
/// cannot stop a head from replacing it. A head of a third party follows the same policy with
/// <see cref="Keel.Extensions.Defaults.KeelDefaults"/>.
/// </para>
/// </remarks>
internal interface IKeelDefault
{
}
