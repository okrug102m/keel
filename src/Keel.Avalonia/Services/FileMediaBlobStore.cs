using System.Security.Cryptography;
using System.Text;
using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// <see cref="IMediaBlobStore"/> over a folder: the bytes of downloaded media are the second level between the
/// memory and the network, so a restart, a container change or an eviction from the memory cache does not
/// download the same picture again.
/// </summary>
/// <remarks>
/// <para>
/// The file name is the SHA-256 of the key, because the key comes from the server and a path is never built
/// from it. The index holds the size and the place in the eviction queue of every record, so
/// <see cref="GetSizeAsync"/> and the budget check never read the records themselves.
/// </para>
/// <para>
/// A record is written under a temporary name and renamed: a reader sees either the old record or the new one,
/// never half of it. At the first call the index is restored from the folder — the size from the files, the
/// eviction order from the time of the last write — and <c>*.tmp</c> files left by a crashed write are
/// removed.
/// </para>
/// <para>
/// Concurrent writes of one key collapse into one operation, and so do concurrent reads: the second caller
/// waits for the same task instead of touching the disk again.
/// </para>
/// <para>
/// Nothing here throws because of the disk: an unreadable folder only means the bytes are downloaded again,
/// and an unwritable one only means they are not kept. Cancellation is the one exception, and it stops the
/// wait of the caller rather than the shared write or read.
/// </para>
/// </remarks>
public sealed class FileMediaBlobStore : IMediaBlobStore, IDisposable, IKeelDefault
{
    /// <summary>Budget of the default store: several hundred previews and tens of animations.</summary>
    public const long DefaultBudgetBytes = 256L * 1024 * 1024;

    /// <summary>
    /// Age after which a <c>*.tmp</c> file is considered abandoned. A live write keeps its temporary file for a
    /// moment, so the threshold separates it from what a crashed process left behind.
    /// </summary>
    public static TimeSpan OrphanedTempFileAge { get; } = TimeSpan.FromHours(1);

    private const string CacheFolderName = "media-cache";
    private const string FileExtension = ".bin";
    private const string TempExtension = ".tmp";

    // The name is the first 128 bits of SHA-256: collisions are excluded for cache keys and the path stays
    // predictable.
    private const int HashChars = 32;

    // How many key-to-name pairs to remember. The table is an accelerator only: when it overflows it is
    // cleared and the names are hashed again.
    private const int NameCacheLimit = 4096;

    // How many folder entries to process between yields while restoring the index.
    private const int IndexYieldBatch = 64;

    private readonly string _folder;
    private readonly long _budgetBytes;

    // Index of the records: the name is the key, the value holds the size and the place in the eviction queue.
    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private readonly LinkedList<string> _order = new();

    // Reads and writes in flight: one key is read and written once, however many callers ask at the same time.
    private readonly Dictionary<string, Task<byte[]?>> _reads = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Task> _writes = new(StringComparer.Ordinal);

    // Key of the application to the file name: SHA-256 is computed once per key, not on every access.
    private readonly Dictionary<string, string> _names = new(StringComparer.Ordinal);

    private readonly object _gate = new();
    private readonly object _namesGate = new();
    private readonly SemaphoreSlim _indexGate = new(1, 1);

    private volatile bool _indexed;
    private long _totalBytes;
    private long _diskReads;
    private long _diskWrites;

    /// <summary>
    /// Creates a store in the local cache folder of <see cref="KeelRuntime.ApplicationName"/> with the default
    /// budget. The folder is created by the first write: the application does not touch the disk until
    /// something is downloaded.
    /// </summary>
    public FileMediaBlobStore()
      : this(DefaultFolder(KeelRuntime.ApplicationName), DefaultBudgetBytes)
    {
    }

    /// <summary>
    /// Creates a store in the default folder of <see cref="KeelRuntime.ApplicationName"/> with the default budget.
    /// </summary>
    /// <returns>Store over the default folder of the application.</returns>
    public static FileMediaBlobStore CreateDefault() => CreateDefault(KeelRuntime.ApplicationName);

    /// <summary>
    /// Creates a store in the default folder of <paramref name="appName"/> with the default budget.
    /// </summary>
    /// <param name="appName">Application name used as the folder under the local application data folder.</param>
    /// <returns>Store over the default folder of the application.</returns>
    /// <exception cref="ArgumentException">The name cannot be used as a folder name.</exception>
    public static FileMediaBlobStore CreateDefault(string appName) =>
      new(DefaultFolder(appName), DefaultBudgetBytes);

    /// <summary>Creates a store in an explicit folder with the default budget.</summary>
    /// <param name="folder">Folder of the records; created on the first write.</param>
    public FileMediaBlobStore(string folder)
      : this(folder, DefaultBudgetBytes)
    {
    }

    /// <summary>
    /// Creates a store in an explicit folder. A test uses this constructor to keep its own copy; an
    /// application replaces the registration to choose another folder or budget.
    /// </summary>
    /// <param name="folder">Folder of the records; created on the first write.</param>
    /// <param name="budgetBytes">Byte limit; a value that is not positive means <see cref="DefaultBudgetBytes"/>.</param>
    public FileMediaBlobStore(string folder, long budgetBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);

        _folder = folder;
        _budgetBytes = budgetBytes > 0 ? budgetBytes : DefaultBudgetBytes;
    }

    /// <summary>Folder of the records.</summary>
    public string Folder => _folder;

    /// <summary>Byte limit of the store.</summary>
    public long BudgetBytes => _budgetBytes;

    /// <summary>How many times a record was read from the disk. A test checks the single-flight read with it.</summary>
    internal long DiskReads => Interlocked.Read(ref _diskReads);

    /// <summary>How many times a record was written to the disk. A test checks the single-flight write with it.</summary>
    internal long DiskWrites => Interlocked.Read(ref _diskWrites);

    /// <summary>
    /// Test seam: awaited when a shared read or write starts, before the disk is touched. It lets a test hold
    /// the operation open and check that the other callers of the key join it instead of starting their own.
    /// </summary>
    internal Func<Task>? DiskAccessGate { get; set; }

    /// <inheritdoc />
    public ValueTask<byte[]?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return ValueTask.FromResult<byte[]?>(null);
        }

        return ReadCoalescedAsync(FileNameFor(key), cancellationToken);
    }

    /// <inheritdoc />
    public ValueTask SetAsync(string key, byte[] bytes, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key) || bytes is null || bytes.Length == 0)
        {
            return ValueTask.CompletedTask;
        }

        return WriteCoalescedAsync(FileNameFor(key), bytes, cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return;
        }

        cancellationToken.ThrowIfCancellationRequested();
        await EnsureIndexedAsync(cancellationToken).ConfigureAwait(false);

        Remove(FileNameFor(key));
    }

    /// <inheritdoc />
    public async ValueTask<long> GetSizeAsync(CancellationToken cancellationToken = default)
    {
        await EnsureIndexedAsync(cancellationToken).ConfigureAwait(false);

        lock (_gate)
        {
            return _totalBytes;
        }
    }

    /// <inheritdoc />
    public async ValueTask ClearAsync(CancellationToken cancellationToken = default)
    {
        // The index lock is held while the folder is wiped: restoring the index must not see half-deleted
        // records and put them back.
        await _indexGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            lock (_gate)
            {
                _entries.Clear();
                _order.Clear();
                _totalBytes = 0;
                _indexed = true;
            }

            if (!Directory.Exists(_folder))
            {
                return;
            }

            try
            {
                foreach (var path in Directory.EnumerateFiles(_folder))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    TryDelete(path);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // A folder that vanished or became unreadable is already as empty as it can be.
            }
        }
        finally
        {
            _indexGate.Release();
        }
    }

    /// <summary>Releases the lock of the index; the container disposes the singleton at shutdown.</summary>
    public void Dispose() => _indexGate.Dispose();

    private async ValueTask<byte[]?> ReadCoalescedAsync(string name, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureIndexedAsync(cancellationToken).ConfigureAwait(false);

        Task<byte[]?> read;
        lock (_gate)
        {
            if (!_reads.TryGetValue(name, out var existing))
            {
                // The shared read carries no token: a cancellation stops the wait of one caller, and the
                // others still get the bytes of the same disk read.
                existing = ReadRecordAsync(name);
                _reads.Add(name, existing);
            }

            read = existing;
        }

        try
        {
            return await read.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            ForgetPending(_reads, name, read);
        }
    }

    private async ValueTask WriteCoalescedAsync(string name, byte[] bytes, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureIndexedAsync(cancellationToken).ConfigureAwait(false);

        if (!TryEnsureFolder())
        {
            return;
        }

        Task write;
        lock (_gate)
        {
            if (!_writes.TryGetValue(name, out var existing))
            {
                existing = WriteRecordAsync(name, bytes);
                _writes.Add(name, existing);
            }

            // A write of the same key that is already running wins: the bytes of the second caller are the
            // same media, and a second rename would only repeat the work.
            write = existing;
        }

        try
        {
            await write.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            ForgetPending(_writes, name, write);
        }
    }

    private async Task<byte[]?> ReadRecordAsync(string name)
    {
        // The yield lets callers that arrive in the same batch join this read instead of starting their own:
        // the record is already visible in the pending table, and the disk is touched one step later.
        await Task.Yield();

        if (DiskAccessGate is { } gate)
        {
            await gate().ConfigureAwait(false);
        }

        if (!TryGetSize(name, out var expected))
        {
            return null;
        }

        byte[] bytes;
        try
        {
            bytes = await File.ReadAllBytesAsync(PathFor(name)).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            ForgetIfUnchanged(name, expected);
            return null;
        }

        Interlocked.Increment(ref _diskReads);

        if (bytes.Length != 0 && bytes.Length == expected && TryGetSize(name, out var current) && current == expected)
        {
            return bytes;
        }

        // A file that disagrees with the index is truncated or was replaced while this read was in flight;
        // dropping it means the next read downloads the media once more.
        ForgetIfUnchanged(name, expected);
        return null;
    }

    private async Task WriteRecordAsync(string name, byte[] bytes)
    {
        // See ReadRecordAsync: the yield gives the other callers of the same key a chance to join this write.
        await Task.Yield();

        if (DiskAccessGate is { } gate)
        {
            await gate().ConfigureAwait(false);
        }

        var path = PathFor(name);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + TempExtension;

        try
        {
            await File.WriteAllBytesAsync(temporary, bytes).ConfigureAwait(false);

            // A rename inside one folder is atomic: a reader sees either the old record or the new one.
            File.Move(temporary, path, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            TryDelete(temporary);
            return;
        }

        Interlocked.Increment(ref _diskWrites);

        Remember(name, bytes.Length);
        Trim();
    }

    private void Remember(string name, long bytes)
    {
        lock (_gate)
        {
            if (_entries.TryGetValue(name, out var existing))
            {
                _totalBytes += bytes - existing.Bytes;
                _order.Remove(existing.Node);
                existing.Bytes = bytes;
                _order.AddLast(existing.Node);
                return;
            }

            var node = _order.AddLast(name);
            _entries.Add(name, new Entry(bytes, node));
            _totalBytes += bytes;
        }
    }

    /// <summary>
    /// Evicts the oldest records until the store is back within the budget. The files are deleted outside the
    /// lock: the index no longer points at them.
    /// </summary>
    private void Trim()
    {
        List<string> expired = [];

        lock (_gate)
        {
            var node = _order.First;

            while (_totalBytes > _budgetBytes && node is not null)
            {
                var next = node.Next;

                if (_entries.Remove(node.Value, out var entry))
                {
                    _order.Remove(node);
                    _totalBytes -= entry.Bytes;
                    expired.Add(PathFor(node.Value));
                }

                node = next;
            }
        }

        foreach (var path in expired)
        {
            TryDelete(path);
        }
    }

    private void Remove(string name)
    {
        var path = PathFor(name);

        lock (_gate)
        {
            if (_entries.Remove(name, out var entry))
            {
                _order.Remove(entry.Node);
                _totalBytes -= entry.Bytes;
            }
        }

        TryDelete(path);
    }

    private void ForgetIfUnchanged(string name, long expected)
    {
        bool removed;

        lock (_gate)
        {
            removed = _entries.TryGetValue(name, out var entry) && entry.Bytes == expected;

            if (removed)
            {
                _entries.Remove(name);
                _order.Remove(entry!.Node);
                _totalBytes -= entry.Bytes;
            }
        }

        if (removed)
        {
            TryDelete(PathFor(name));
        }
    }

    private bool TryGetSize(string name, out long bytes)
    {
        lock (_gate)
        {
            if (_entries.TryGetValue(name, out var entry))
            {
                bytes = entry.Bytes;
                return true;
            }
        }

        bytes = 0;
        return false;
    }

    private void ForgetPending<T>(Dictionary<string, T> pending, string name, T task)
      where T : class
    {
        lock (_gate)
        {
            if (pending.TryGetValue(name, out var current) && ReferenceEquals(current, task))
            {
                pending.Remove(name);
            }
        }
    }

    private ValueTask EnsureIndexedAsync(CancellationToken cancellationToken) =>
      _indexed ? ValueTask.CompletedTask : IndexOnceAsync(cancellationToken);

    /// <summary>
    /// Restores the index from the folder once: the first caller builds it, and the others wait for the same
    /// operation.
    /// </summary>
    private async ValueTask IndexOnceAsync(CancellationToken cancellationToken)
    {
        await _indexGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_indexed)
            {
                return;
            }

            await BuildIndexAsync(cancellationToken).ConfigureAwait(false);
            _indexed = true;
        }
        finally
        {
            _indexGate.Release();
        }

        Trim();
    }

    /// <summary>
    /// Builds the index from the folder: the size comes from the files, the eviction order from the time of the
    /// last write. Abandoned <c>*.tmp</c> files and empty records are removed on the way.
    /// </summary>
    private async ValueTask BuildIndexAsync(CancellationToken cancellationToken)
    {
        if (!Directory.Exists(_folder))
        {
            return;
        }

        List<(string Name, long Bytes, DateTime WrittenAt)> found = [];

        try
        {
            foreach (var path in Directory.EnumerateFiles(_folder))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var extension = Path.GetExtension(path);

                if (string.Equals(extension, TempExtension, StringComparison.Ordinal))
                {
                    DeleteOrphanedTemp(path);
                    continue;
                }

                if (!string.Equals(extension, FileExtension, StringComparison.Ordinal))
                {
                    continue;
                }

                var name = Path.GetFileNameWithoutExtension(path);

                if (name.Length != HashChars)
                {
                    continue;
                }

                long size;
                DateTime writtenAt;

                try
                {
                    var info = new FileInfo(path);
                    size = info.Length;
                    writtenAt = info.LastWriteTimeUtc;
                }
                catch (IOException)
                {
                    continue;
                }

                if (size <= 0)
                {
                    TryDelete(path);
                    continue;
                }

                found.Add((name, size, writtenAt));

                // The folder is enumerated synchronously: yield every few records so a cold start does not take
                // the thread for itself.
                if (found.Count % IndexYieldBatch == 0)
                {
                    await Task.Yield();
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A folder that cannot be read now is an empty cache: the next run indexes what is there.
        }

        found.Sort(static (left, right) => left.WrittenAt.CompareTo(right.WrittenAt));

        lock (_gate)
        {
            _entries.Clear();
            _order.Clear();
            _totalBytes = 0;

            foreach (var (name, bytes, _) in found)
            {
                var node = _order.AddLast(name);
                _entries[name] = new Entry(bytes, node);
                _totalBytes += bytes;
            }
        }
    }

    /// <summary>
    /// Deletes a temporary file left by a crashed write. A fresh <c>*.tmp</c> belongs to a write in flight and
    /// is about to be renamed, so it stays.
    /// </summary>
    private static void DeleteOrphanedTemp(string path)
    {
        try
        {
            var info = new FileInfo(path);

            if (info.Exists && DateTime.UtcNow - info.LastWriteTimeUtc < OrphanedTempFileAge)
            {
                return;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return;
        }

        TryDelete(path);
    }

    private bool TryEnsureFolder()
    {
        try
        {
            Directory.CreateDirectory(_folder);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private string PathFor(string name) => Path.Combine(_folder, name + FileExtension);

    /// <summary>
    /// The file name of a key. A repeated access takes the ready name: SHA-256 and the hex string are computed
    /// once per key, not on every read and write.
    /// </summary>
    private string FileNameFor(string key)
    {
        lock (_namesGate)
        {
            if (_names.TryGetValue(key, out var cached))
            {
                return cached;
            }
        }

        var name = Hash(key);

        lock (_namesGate)
        {
            if (_names.Count >= NameCacheLimit)
            {
                _names.Clear();
            }

            _names[key] = name;
        }

        return name;
    }

    private static string Hash(string value)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(hash, 0, HashChars / 2).ToLowerInvariant();
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The file is held by a reader: the next cleanup takes it.
        }
    }

    private static string DefaultFolder(string appName)
    {
        ApplicationNameRules.Validate(appName, nameof(appName));

        // LocalApplicationData is the per-user folder a roaming profile does not carry: a media cache is
        // downloaded again, and copying hundreds of megabytes at every logon is not worth it. An empty answer
        // is normal in a fresh container, so the temporary folder takes over instead of writing next to the
        // binary.
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrEmpty(root))
        {
            root = Path.GetTempPath();
        }

        return Path.Combine(root, appName, CacheFolderName);
    }

    private sealed class Entry(long bytes, LinkedListNode<string> node)
    {
        public long Bytes { get; set; } = bytes;

        public LinkedListNode<string> Node { get; } = node;
    }
}
