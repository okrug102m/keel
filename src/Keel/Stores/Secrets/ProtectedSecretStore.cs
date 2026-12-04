
namespace Keel.Stores.Secrets;

/// <summary>
/// <see cref="Keel.Abstractions.Stores.ISecureStore"/> over an <see cref="Keel.Abstractions.Stores.IAppStorage"/> and a protector: the payload of
/// <see cref="Keel.Abstractions.Services.ISecretProtector"/> is kept as Base64 under <c>secrets/</c> of
/// <see cref="Keel.Models.Storage.AppStorageRoot.AppData"/>.
/// </summary>
/// <remarks>
/// <para>
/// The platform decides what the bytes mean, and this type only carries them: DPAPI on Windows, the Android
/// Keystore and WebCrypto all protect the value before it reaches the storage. A head whose mechanism keeps the
/// secret itself — the Keychain of macOS and iOS — implements <see cref="Keel.Abstractions.Stores.ISecureStore"/> directly and does not
/// use this class.
/// </para>
/// <para>
/// The storage write is the atomic one of <see cref="Keel.Abstractions.Stores.IAppStorage"/>: a reader sees the previous payload or the
/// new one, never half of a Base64 string. A payload that is not valid Base64, one a previous machine account
/// protected and a protector that refuses to work all read as <c>null</c>. A protector that answered <c>null</c>
/// and a storage that refused the write make <see cref="Keel.Stores.Secrets.SecureStoreBase.TrySetAsync"/> answer <c>false</c>.
/// </para>
/// </remarks>
public sealed class ProtectedSecretStore : SecureStoreBase, IKeelDefault
{
    private const string Folder = "secrets";

    private readonly IAppStorage _storage;
    private readonly ISecretProtector _protector;

    /// <summary>Creates the store over a storage and the protector of the platform.</summary>
    /// <param name="storage">Storage the protected payloads are kept in.</param>
    /// <param name="protector">Mechanism that protects a value for its key.</param>
    public ProtectedSecretStore(IAppStorage storage, ISecretProtector protector)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(protector);

        _storage = storage;
        _protector = protector;
    }

    /// <inheritdoc />
    public override bool IsSupported => _protector.IsSupported;

    /// <inheritdoc />
    protected override async ValueTask<byte[]?> ReadSecretAsync(
      string key,
      CancellationToken cancellationToken)
    {
        var result = await _storage
          .TryReadTextAsync(AppStorageRoot.AppData, KeyFor(key), cancellationToken)
          .ConfigureAwait(false);

        if (result.IsUnavailable)
        {
            try
            {
                KeelRuntime.UnhandledError?.Invoke(new IOException($"The secret '{key}' is unavailable."));
            }
            catch (Exception)
            {
                // The sink belongs to the application; a broken sink must not turn a missing secret into a failure.
            }

            return null;
        }

        if (string.IsNullOrEmpty(result.Text))
        {
            return null;
        }

        // A broken Base64 string is a payload of another version or of an interrupted write: it reads as absent.
        byte[] payload;

        try
        {
            payload = Convert.FromBase64String(result.Text);
        }
        catch (FormatException)
        {
            return null;
        }
        var secret = await _protector
          .UnprotectAsync(key, payload, cancellationToken)
          .ConfigureAwait(false);

        return secret?.ToArray();
    }

    /// <inheritdoc />
    protected override async ValueTask<bool> TryWriteSecretAsync(
      string key,
      ReadOnlyMemory<byte> secret,
      CancellationToken cancellationToken)
    {
        var payload = await _protector
          .ProtectAsync(key, secret, cancellationToken)
          .ConfigureAwait(false);

        if (payload is null)
        {
            // The platform refused to protect the value; writing the plain bytes is not an option.
            return false;
        }

        return await _storage
          .TryWriteAsync(
            AppStorageRoot.AppData,
            KeyFor(key),
            Convert.ToBase64String(payload),
            cancellationToken)
          .ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask WriteSecretAsync(
      string key,
      ReadOnlyMemory<byte> secret,
      CancellationToken cancellationToken)
    {
        _ = await TryWriteSecretAsync(key, secret, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async ValueTask DeleteSecretAsync(string key, CancellationToken cancellationToken) =>
      _ = await _storage
        .DeleteAsync(AppStorageRoot.AppData, KeyFor(key), cancellationToken)
        .ConfigureAwait(false);

    private static string KeyFor(string key) => Folder + "/" + key;
}
