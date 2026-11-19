using System.Runtime.InteropServices;
using System.Text;
using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// <see cref="ISecureStore"/> of macOS: a generic password of the login Keychain, one item per key, readable by
/// the application that wrote it.
/// </summary>
/// <remarks>
/// <para>
/// The secret itself lives in the Keychain, so there is no payload to encrypt and no file to guard: the store is
/// an <see cref="ISecureStore"/> rather than an <see cref="Keel.Abstractions.ISecretProtector"/> over the
/// storage. The service name is the framework name and the account is the key, which keeps the entries of
/// different applications apart.
/// </para>
/// <para>
/// The keychain API is reached through <c>Security.framework</c> and <c>CoreFoundation.framework</c>: the
/// managed <c>Security</c> namespace exists only for the Apple target frameworks, and the desktop assembly is
/// built for plain <c>net10.0</c>. <see cref="IsSupported"/> is <c>false</c> outside macOS, where no native
/// library is loaded at all.
/// </para>
/// <para>
/// A locked keychain, a refused access and an item written by another application all read as <c>null</c>.
/// </para>
/// </remarks>
public sealed class MacKeychainSecretStore : SecureStoreBase, IKeelDefault
{
    private const string Service = "Keel";

    /// <inheritdoc />
    public override bool IsSupported => OperatingSystem.IsMacOS();

    /// <inheritdoc />
    protected override ValueTask<byte[]?> ReadSecretAsync(string key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return new ValueTask<byte[]?>(MacKeychain.Read(Service, key));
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

        return new ValueTask<bool>(MacKeychain.Write(Service, key, secret.ToArray()));
    }

    /// <inheritdoc />
    protected override ValueTask DeleteSecretAsync(string key, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        MacKeychain.Delete(Service, key);

        return ValueTask.CompletedTask;
    }
}

/// <summary>
/// The few calls of <c>Security.framework</c> a generic password needs, with the Core Foundation objects they
/// exchange. The type is internal: the store above is the API.
/// </summary>
internal static class MacKeychain
{
    private const string SecurityPath = "/System/Library/Frameworks/Security.framework/Security";
    private const string CoreFoundationPath = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

    // kCFStringEncodingUTF8, the encoding kSecAttrService and kSecAttrAccount expect.
    private const uint Utf8Encoding = 0x08000100;

    private const int ErrSecSuccess = 0;
    private const int ErrSecItemNotFound = -25300;

    private static readonly Lazy<Handles> Native = new(static () => new Handles());

    /// <summary>Reads the password stored for the service and account, or <c>null</c> when there is none.</summary>
    internal static byte[]? Read(string service, string account)
    {
        var native = Native.Value;
        var query = native.CreateQuery(service, account, withData: true);

        try
        {
            var status = SecItemCopyMatching(query, out var data);

            if (status != ErrSecSuccess || data == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                var length = (int)CFDataGetLength(data);

                if (length <= 0)
                {
                    return [];
                }

                var bytes = new byte[length];
                Marshal.Copy(CFDataGetBytePtr(data), bytes, 0, length);

                return bytes;
            }
            finally
            {
                CFRelease(data);
            }
        }
        finally
        {
            CFRelease(query);
        }
    }

    /// <summary>Adds the password for the service and account, or replaces the one already there.</summary>
    /// <param name="service">Service of the item.</param>
    /// <param name="account">Account of the item.</param>
    /// <param name="secret">Bytes of the password.</param>
    /// <returns><c>true</c> when the Keychain keeps the value; <c>false</c> when it refused.</returns>
    internal static bool Write(string service, string account, byte[] secret)
    {
        var native = Native.Value;
        var query = native.CreateQuery(service, account, withData: false);
        var value = CFDataCreate(IntPtr.Zero, secret, secret.Length);
        var update = native.CreateDictionary();
        CFDictionaryAddValue(update, native.ValueData, value);

        try
        {
            var status = SecItemUpdate(query, update);

            if (status == ErrSecSuccess)
            {
                return true;
            }

            if (status != ErrSecItemNotFound)
            {
                // A locked keychain or a refused access: the previous value stays and the caller learns it.
                return false;
            }

            var attributes = native.CreateQuery(service, account, withData: false);
            CFDictionaryAddValue(attributes, native.ValueData, value);

            try
            {
                return SecItemAdd(attributes, IntPtr.Zero) == ErrSecSuccess;
            }
            finally
            {
                CFRelease(attributes);
            }
        }
        finally
        {
            CFRelease(update);
            CFRelease(value);
            CFRelease(query);
        }
    }

    /// <summary>Deletes the password for the service and account; an absent item is not an error.</summary>
    internal static void Delete(string service, string account)
    {
        var native = Native.Value;
        var query = native.CreateQuery(service, account, withData: false);

        try
        {
            _ = SecItemDelete(query);
        }
        finally
        {
            CFRelease(query);
        }
    }

    private static void AddString(IntPtr dictionary, IntPtr key, string value)
    {
        // A C string of the requested encoding ends with a zero byte; the marshaller is not asked to guess.
        var text = CFStringCreateWithCString(IntPtr.Zero, Encoding.UTF8.GetBytes(value + "\0"), Utf8Encoding);

        try
        {
            CFDictionaryAddValue(dictionary, key, text);
        }
        finally
        {
            CFRelease(text);
        }
    }

    private static IntPtr Symbol(IntPtr library, string name) =>
      Marshal.ReadIntPtr(NativeLibrary.GetExport(library, name));

    [DllImport(SecurityPath)]
    private static extern int SecItemAdd(IntPtr attributes, IntPtr result);

    [DllImport(SecurityPath)]
    private static extern int SecItemCopyMatching(IntPtr query, out IntPtr result);

    [DllImport(SecurityPath)]
    private static extern int SecItemUpdate(IntPtr query, IntPtr attributes);

    [DllImport(SecurityPath)]
    private static extern int SecItemDelete(IntPtr query);

    [DllImport(CoreFoundationPath)]
    private static extern IntPtr CFDictionaryCreateMutable(
      IntPtr allocator,
      nint capacity,
      IntPtr keyCallBacks,
      IntPtr valueCallBacks);

    [DllImport(CoreFoundationPath)]
    private static extern void CFDictionaryAddValue(IntPtr dictionary, IntPtr key, IntPtr value);

    [DllImport(CoreFoundationPath)]
    private static extern IntPtr CFStringCreateWithCString(IntPtr allocator, byte[] value, uint encoding);

    [DllImport(CoreFoundationPath)]
    private static extern IntPtr CFDataCreate(IntPtr allocator, byte[] bytes, nint length);

    [DllImport(CoreFoundationPath)]
    private static extern IntPtr CFDataGetBytePtr(IntPtr data);

    [DllImport(CoreFoundationPath)]
    private static extern nint CFDataGetLength(IntPtr data);

    [DllImport(CoreFoundationPath)]
    private static extern void CFRelease(IntPtr value);

    private sealed class Handles
    {
        internal Handles()
        {
            var security = NativeLibrary.Load(SecurityPath);
            var coreFoundation = NativeLibrary.Load(CoreFoundationPath);

            Class = Symbol(security, "kSecClass");
            ClassGenericPassword = Symbol(security, "kSecClassGenericPassword");
            AttrService = Symbol(security, "kSecAttrService");
            AttrAccount = Symbol(security, "kSecAttrAccount");
            ValueData = Symbol(security, "kSecValueData");
            ReturnData = Symbol(security, "kSecReturnData");
            MatchLimit = Symbol(security, "kSecMatchLimit");
            MatchLimitOne = Symbol(security, "kSecMatchLimitOne");
            BooleanTrue = Symbol(coreFoundation, "kCFBooleanTrue");

            // The callback tables are structs and not references: the address of the export is what the
            // dictionary expects.
            KeyCallBacks = NativeLibrary.GetExport(coreFoundation, "kCFTypeDictionaryKeyCallBacks");
            ValueCallBacks = NativeLibrary.GetExport(coreFoundation, "kCFTypeDictionaryValueCallBacks");
        }

        internal IntPtr Class { get; }

        internal IntPtr ClassGenericPassword { get; }

        internal IntPtr AttrService { get; }

        internal IntPtr AttrAccount { get; }

        internal IntPtr ValueData { get; }

        internal IntPtr ReturnData { get; }

        internal IntPtr MatchLimit { get; }

        internal IntPtr MatchLimitOne { get; }

        internal IntPtr BooleanTrue { get; }

        internal IntPtr KeyCallBacks { get; }

        internal IntPtr ValueCallBacks { get; }

        /// <summary>Builds the dictionary that names one generic password.</summary>
        /// <param name="service">Service of the item.</param>
        /// <param name="account">Account of the item, which is the key of the store.</param>
        /// <param name="withData">Whether the query asks for the data instead of naming the item.</param>
        /// <returns>A dictionary the caller releases.</returns>
        internal IntPtr CreateQuery(string service, string account, bool withData)
        {
            var query = CreateDictionary();

            CFDictionaryAddValue(query, Class, ClassGenericPassword);
            AddString(query, AttrService, service);
            AddString(query, AttrAccount, account);

            if (withData)
            {
                CFDictionaryAddValue(query, ReturnData, BooleanTrue);
                CFDictionaryAddValue(query, MatchLimit, MatchLimitOne);
            }

            return query;
        }

        /// <summary>Creates an empty mutable dictionary with the Core Foundation callback tables.</summary>
        /// <returns>A dictionary the caller releases.</returns>
        internal IntPtr CreateDictionary() =>
          CFDictionaryCreateMutable(IntPtr.Zero, 0, KeyCallBacks, ValueCallBacks);
    }
}
