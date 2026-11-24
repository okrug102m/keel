namespace Keel.Services.Media;

/// <summary>
/// Sizes and eviction order of the records of a <see cref="FileMediaBlobStore"/>. Kept apart from the disk:
/// the budget check and <see cref="Keel.Abstractions.Stores.IMediaBlobStore.GetSizeAsync"/> never touch a file.
/// </summary>
internal sealed class MediaBlobIndex(long budgetBytes)
{
    private readonly object _gate = new();
    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private readonly LinkedList<string> _order = new();
    private long _totalBytes;

    public long TotalBytes
    {
        get
        {
            lock (_gate)
            {
                return _totalBytes;
            }
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _entries.Clear();
            _order.Clear();
            _totalBytes = 0;
        }
    }

    public void Restore(IEnumerable<(string Name, long Bytes)> records)
    {
        lock (_gate)
        {
            _entries.Clear();
            _order.Clear();
            _totalBytes = 0;

            foreach (var (name, bytes) in records)
            {
                var node = _order.AddLast(name);
                _entries[name] = new Entry(bytes, node);
                _totalBytes += bytes;
            }
        }
    }

    public void Remember(string name, long bytes)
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

    /// <summary>Drops the oldest records until the budget fits and returns the names to delete.</summary>
    public IReadOnlyList<string> Trim()
    {
        List<string> expired = [];

        lock (_gate)
        {
            var node = _order.First;

            while (_totalBytes > budgetBytes && node is not null)
            {
                var next = node.Next;

                if (_entries.Remove(node.Value, out var entry))
                {
                    _order.Remove(node);
                    _totalBytes -= entry.Bytes;
                    expired.Add(node.Value);
                }

                node = next;
            }
        }

        return expired;
    }

    public void Remove(string name)
    {
        lock (_gate)
        {
            if (_entries.Remove(name, out var entry))
            {
                _order.Remove(entry.Node);
                _totalBytes -= entry.Bytes;
            }
        }
    }

    public bool ForgetIfUnchanged(string name, long expected)
    {
        lock (_gate)
        {
            if (!_entries.TryGetValue(name, out var entry) || entry.Bytes != expected)
            {
                return false;
            }

            _entries.Remove(name);
            _order.Remove(entry.Node);
            _totalBytes -= entry.Bytes;
            return true;
        }
    }

    public bool TryGetSize(string name, out long bytes)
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

    private sealed class Entry(long bytes, LinkedListNode<string> node)
    {
        public long Bytes { get; set; } = bytes;

        public LinkedListNode<string> Node { get; } = node;
    }
}
