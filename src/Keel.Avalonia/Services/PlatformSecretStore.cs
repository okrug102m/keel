using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// Chooses the secure store of the desktop head: DPAPI on Windows, the Keychain on macOS and an owned file with
/// the <c>0600</c> mode on the other systems.
/// </summary>
/// <remarks>
/// <para>
/// The choice is made once, when the container builds the singleton, so a screen never branches on the platform
/// itself: it asks <see cref="ISecureStore.IsSupported"/> and keeps working.
/// </para>
/// <para>
/// Linux gets <see cref="UnencryptedSecretProtector"/>, whose remark explains the model: the file belongs to
/// the account and nothing encrypts it. A head that needs more registers its own <see cref="ISecureStore"/>
/// through <c>services.Replace</c>.
/// </para>
/// </remarks>
public static class PlatformSecretStore
{
    /// <summary>
    /// Creates the store of the operating system the process runs on.
    /// </summary>
    /// <param name="storage">Storage the payloads are kept in on the systems that need a file.</param>
    /// <returns>The store of the platform.</returns>
    public static ISecureStore CreateDefault(IAppStorage storage)
    {
        ArgumentNullException.ThrowIfNull(storage);

        if (OperatingSystem.IsWindows())
        {
            return new ProtectedSecretStore(storage, new DpapiSecretProtector());
        }

        if (OperatingSystem.IsMacOS())
        {
            return new MacKeychainSecretStore();
        }

        return new ProtectedSecretStore(storage, new UnencryptedSecretProtector());
    }
}
