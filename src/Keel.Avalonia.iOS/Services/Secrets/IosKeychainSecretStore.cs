using Security;

using Keel.Stores.Secrets;

namespace Keel.Services.Secrets;

/// <summary>
/// <see cref="Keel.Abstractions.Stores.ISecureStore"/> of iOS: a generic password of the Keychain, one item per key,
/// readable by this application only.
/// </summary>
/// <remarks>
/// <para>
/// The Keychain owns the value, so the store has no payload to encrypt and no file to guard: a rewrite replaces
/// the item instead of writing bytes somewhere else. The service name is the framework name and the account is
/// the key, which keeps the entries of different applications apart.
/// </para>
/// <para>
/// A locked device, an item of another application and a refusal of the system all read as <c>null</c>, and a
/// write the system declines keeps nothing and makes <c>TrySetAsync</c> answer <c>false</c> — the application then
/// treats the secret as absent.
/// </para>
/// </remarks>
public sealed class IosKeychainSecretStore : SecureStoreBase, IKeelDefault
{
    private const string Service = "Keel";

    /// <inheritdoc />
    public override bool IsSupported => true;

    /// <inheritdoc />
    protected override ValueTask<byte[]?> ReadSecretAsync(string key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var record = SecKeyChain.QueryAsRecord(QueryFor(key), out var status);

        return new ValueTask<byte[]?>(
          status == SecStatusCode.Success && record?.ValueData is not null
            ? record.ValueData.ToArray()
            : null);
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
    protected override ValueTask<bool> TryWriteSecretAsync(
      string key,
      ReadOnlyMemory<byte> secret,
      CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var record = QueryFor(key);
        record.ValueData = NSData.FromArray(secret.ToArray());

        var status = SecKeyChain.Add(record);

        // The Keychain has no “replace”: an existing item is removed and added again with the new data.
        if (status == SecStatusCode.DuplicateItem)
        {
            _ = SecKeyChain.Remove(QueryFor(key));
            status = SecKeyChain.Add(record);
        }

        return new ValueTask<bool>(status == SecStatusCode.Success);
    }

    /// <inheritdoc />
    protected override ValueTask DeleteSecretAsync(string key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _ = SecKeyChain.Remove(QueryFor(key));

        return ValueTask.CompletedTask;
    }

    private static SecRecord QueryFor(string key) =>
      new(SecKind.GenericPassword)
      {
          Service = Service,
          Account = key,
      };
}
