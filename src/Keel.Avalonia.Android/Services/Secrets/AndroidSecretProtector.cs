using System.Text;
using Android.Security.Keystore;
using Java.Security;
using Javax.Crypto;
using Javax.Crypto.Spec;
using Keel.Abstractions.Services;


namespace Keel.Services.Secrets;

/// <summary>
/// <see cref="ISecretProtector"/> of Android: AES-GCM with a key of the Android Keystore. The key never leaves
/// the system — it is generated inside the Keystore and used through a <see cref="Cipher"/> handle — and the
/// encrypted payload is kept by the store in the private folder of the application.
/// </summary>
/// <remarks>
/// <para>
/// The key is bound to this application: another package cannot read it even on a rooted device, and a backup of
/// the files without the Keystore entry opens nothing. The IV of every write goes in front of the ciphertext, so
/// the same value written twice does not give the same bytes, and the key of the entry travels as associated
/// data, so a payload copied to another key does not decrypt.
/// </para>
/// <para>
/// A Keystore that cannot be opened, a key removed by the user and a payload of another installation all give
/// <c>null</c> from the protector; the store then reports the secret as absent and the application asks for it
/// again. The alias is stable, so a reinstall that keeps the application data keeps the key.
/// </para>
/// </remarks>
public sealed class AndroidSecretProtector : ISecretProtector
{
    private const string Alias = "keel-secrets";
    private const string KeyStoreName = "AndroidKeyStore";
    private const string Transformation = "AES/GCM/NoPadding";
    private const int IvLength = 12;
    private const int TagBits = 128;

    /// <inheritdoc />
    public bool IsSupported => OperatingSystem.IsAndroidVersionAtLeast(23);

    /// <inheritdoc />
    public ValueTask<byte[]?> ProtectAsync(
      string key,
      ReadOnlyMemory<byte> secret,
      CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            using var cipher = Cipher.GetInstance(Transformation)!;
            cipher.Init(CipherMode.EncryptMode, GetOrCreateKey());
            cipher.UpdateAAD(Encoding.UTF8.GetBytes(key));

            var iv = cipher.GetIV()!;
            var encrypted = cipher.DoFinal(secret.ToArray())!;

            var payload = new byte[iv.Length + encrypted.Length];
            Buffer.BlockCopy(iv, 0, payload, 0, iv.Length);
            Buffer.BlockCopy(encrypted, 0, payload, iv.Length, encrypted.Length);

            return new ValueTask<byte[]?>(payload);
        }
        catch (Java.Lang.Exception)
        {
            return new ValueTask<byte[]?>((byte[]?)null);
        }
    }

    /// <inheritdoc />
    public ValueTask<ReadOnlyMemory<byte>?> UnprotectAsync(
      string key,
      ReadOnlyMemory<byte> payload,
      CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        cancellationToken.ThrowIfCancellationRequested();

        // A payload shorter than the IV was not written by this protector, and the Keystore would only fail.
        if (payload.Length <= IvLength)
        {
            return new ValueTask<ReadOnlyMemory<byte>?>((ReadOnlyMemory<byte>?)null);
        }

        try
        {
            var iv = payload.Span[..IvLength].ToArray();
            var encrypted = payload.Span[IvLength..].ToArray();

            using var cipher = Cipher.GetInstance(Transformation)!;
            cipher.Init(CipherMode.DecryptMode, GetOrCreateKey(), new GCMParameterSpec(TagBits, iv));
            cipher.UpdateAAD(Encoding.UTF8.GetBytes(key));

            var secret = cipher.DoFinal(encrypted)!;

            return new ValueTask<ReadOnlyMemory<byte>?>(new ReadOnlyMemory<byte>(secret));
        }
        catch (Java.Lang.Exception)
        {
            return new ValueTask<ReadOnlyMemory<byte>?>((ReadOnlyMemory<byte>?)null);
        }
    }

    private static IKey GetOrCreateKey()
    {
        using var keyStore = KeyStore.GetInstance(KeyStoreName)!;
        keyStore.Load(null, null);

        if (!keyStore.ContainsAlias(Alias))
        {
            using var generator = KeyGenerator.GetInstance(KeyProperties.KeyAlgorithmAes!, KeyStoreName)!;
            var spec = new KeyGenParameterSpec.Builder(Alias, KeyStorePurpose.Encrypt | KeyStorePurpose.Decrypt)
              .SetBlockModes(KeyProperties.BlockModeGcm!)
              .SetEncryptionPaddings(KeyProperties.EncryptionPaddingNone!)
              .Build();

            generator.Init(spec);
            generator.GenerateKey();
        }

        return keyStore.GetKey(Alias, null)!;
    }
}
