# Storage, settings and secrets

**Use when** a screen reads a file, keeps a setting, or stores a token, and the code currently uses
`File.ReadAllText`, `Preferences`, `localStorage`, `SecureStorage` or `ProtectedData` directly.

**README:** `#storage-and-settings`, `#secrets`.

## Replace

```csharp
var text = await storage.ReadTextAsync(AppStorageRoot.AppData, "drafts/one.txt", token);
if (!await storage.TryWriteAsync(AppStorageRoot.AppData, "drafts/one.txt", text, token))
    Status = "Draft was not saved: read-only folder or full disk.";

var draft = await settings.GetAsync<Draft>("editor/draft", token);   // default when absent/broken
await settings.SetAsync("editor/draft", draft, token);

if (secrets.IsSupported)
{
    await secrets.SetAsync("auth/token", token, cancellationToken);
    var value = await secrets.GetAsync("auth/token", cancellationToken);
    await secrets.RemoveAsync("auth/token", cancellationToken);
}
```

| Port | Members |
|---|---|
| `IAppStorage` | `ReadTextAsync`, `WriteTextAsync`, `TryWriteAsync`, `ExistsAsync`, `DeleteAsync`, `ListAsync` over `AppData` / `Cache` / `Temporary` |
| `ISettingsStore` | `GetAsync<T>`, `SetAsync<T>`, `RemoveAsync`; JSON, with a schema version |
| `ISecureStore` | `IsSupported`, `GetAsync`, `SetAsync`, `RemoveAsync`; the platform protects the value |

- Nothing throws because a file is missing, read-only or the quota is full: a read answers `null`/`default`, a
  delete `false`, a write completes, and only `TryWriteAsync`/`TrySetAsync` report the refusal.
- Folders: `<application data>/<ApplicationName>/`, window placements next to settings, media cache in the local
  application data, temporary in temp. Keel reads only the current application folders.
- Trimmed/AOT settings need your own `JsonSerializerContext` (for example a user-defined `AppJsonContext`, not a
  Keel type): `new FileSettingsStore(storage, AppJsonContext.Default)`.
- Platform mechanisms: DPAPI (Windows) / Keychain (macOS) / `0600` file (Linux); Keystore (Android); Keychain (iOS);
  WebCrypto in IndexedDB in a secure context (Web).

**Platforms:** files everywhere except the bare core; Web keeps documents in `localStorage` and has no folders.

**Sample:** no gallery screen; use the README examples and `tests/Keel.Tests/Storage/*` as the executable reference.

**Traps:** wrapping a platform API in a screen; ignoring the return of `TryWriteAsync`; putting a secret into
`ISettingsStore` (it is plain JSON); raising the store version without a plan for documents of another
schema version; relying on a secret surviving an app-data wipe on Android.

**Verify:** tests over a temporary folder and a read-only folder; a Web check that a quota failure answers `false`.
