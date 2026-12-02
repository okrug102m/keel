# Media cache

**Use when** downloaded bytes are fetched again after a restart or a container change, or the code keeps its own
image cache on disk.

**README:** `#media-cache`.

## Replace

```csharp
var key = fileId + "|preview";                 // the variant is part of the key
if (await blobs.GetAsync(key, token) is { } cached) return Decode(cached);

var bytes = await api.PreviewAsync(fileId, token);
await blobs.SetAsync(key, bytes, token);
return Decode(bytes);
```

| Member | Meaning |
|---|---|
| `IsSupported` | whether the head keeps bytes at all; `false` on Web and in the bare core |
| `GetAsync` | bytes or `null` when absent/unreadable |
| `SetAsync` | store/replace; empty key or empty bytes are ignored |
| `TryWriteAsync` | store and report whether it was kept |
| `RemoveAsync`, `ClearAsync` | drop one record or all |
| `GetSizeAsync` | occupied bytes from the index, without reading records |

- `FileMediaBlobStore`: SHA-256 file names, 256 MB budget, LRU eviction; replacement or a different budget goes in
  through `services.Replace`; the same implementation on desktop, Android and iOS.
- In the bare core the port is `NoopMediaBlobStore`; `AddKeelAvalonia` replaces it.
- A memory cache is the application's own layer: this port is disk only.

**Platforms:** Desktop ✅, Android ✅, iOS ✅, Web ◐ (no-op).

**Sample:** none in the gallery; the README example and `tests/Keel.Avalonia.Tests` media tests are the reference.

**Traps:** using one key for all variants; expecting `SetAsync` to throw on a full disk (use `TryWriteAsync`);
keeping a second disk cache in the application; assuming the cache exists on Web.

**Verify:** test `SetAsync` → `GetAsync` → `GetSizeAsync` → `ClearAsync`; a Web test that `IsSupported` is `false`.
