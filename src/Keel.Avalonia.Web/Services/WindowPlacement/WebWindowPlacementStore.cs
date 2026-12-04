using System.Globalization;



namespace Keel.Services.WindowPlacement;

/// <summary>
/// <see cref="IWindowPlacementStore"/> over localStorage of the page. A browser has no windows, but the store is
/// what a web head gets: an application that asks for a saved size reads and writes it like on the desktop, and
/// the value survives a reload of the tab.
/// </summary>
/// <remarks>
/// The interface is synchronous and the storage is not, so the store keeps a copy in memory. The copy is read
/// once from the page when the application starts; a read before that completes answers <c>null</c>, and a write
/// is remembered in the copy and reaches the page when it can. Losing a window position is not worth a thread
/// blocked on the UI loop.
/// </remarks>
public sealed class WebWindowPlacementStore : IWindowPlacementStore, IKeelDefault
{
    private const string StorageKey = "placements";
    private const char EntrySeparator = ';';
    private const char FieldSeparator = '|';

    private readonly IWebStorage _storage;
    private readonly Dictionary<string, WindowPlacementState> _states = new(StringComparer.Ordinal);
    private readonly object _gate = new();
    private Task _lastWrite = Task.CompletedTask;

    /// <summary>Creates the store and starts reading what the page kept from the previous run.</summary>
    /// <param name="storage">Storage of the page.</param>
    public WebWindowPlacementStore(IWebStorage storage)
    {
        ArgumentNullException.ThrowIfNull(storage);

        _storage = storage;

        _ = LoadAsync();
    }

    /// <inheritdoc />
    public WindowPlacementState? TryGet(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        lock (_gate)
        {
            return _states.TryGetValue(id, out var state) ? state : null;
        }
    }

    /// <inheritdoc />
    public void Save(string id, WindowPlacementState state)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(state);

        string text;

        lock (_gate)
        {
            // A state with no size is what a platform reports before the window is measured; it is not worth
            // remembering, and the desktop store skips it for the same reason.
            if (state.Width <= 0 || state.Height <= 0)
            {
                return;
            }

            _states[id] = state;
            text = Serialize(_states);
            _lastWrite = WriteAsync(text, _lastWrite);
        }
    }

    private async Task LoadAsync()
    {
        try
        {
            var text = await _storage.GetAsync(StorageKey).ConfigureAwait(true);

            foreach (var pair in Parse(text))
            {
                lock (_gate)
                {
                    _states.TryAdd(pair.Key, pair.Value);
                }
            }
        }
        catch
        {
            // A first run in a private window: there is no store, and that is not an error.
        }
    }

    private async Task WriteAsync(string text, Task previous)
    {
        try
        {
            await previous.ConfigureAwait(true);
            await _storage.SetAsync(StorageKey, text).ConfigureAwait(true);
        }
        catch
        {
            // Private windows and disabled site data reject the write; geometry is not worth failing a window.
        }
    }

    private static string Serialize(Dictionary<string, WindowPlacementState> states)
    {
        var entries = states.Select(pair => string.Join(
          FieldSeparator,
          Uri.EscapeDataString(pair.Key),
          Number(pair.Value.Left),
          Number(pair.Value.Top),
          Number(pair.Value.Width),
          Number(pair.Value.Height)));

        return string.Join(EntrySeparator, entries);
    }

    private static IEnumerable<KeyValuePair<string, WindowPlacementState>> Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            yield break;
        }

        foreach (var entry in text.Split(EntrySeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var fields = entry.Split(FieldSeparator);

            if (fields.Length != 5
              || !Number(fields[1], out var left)
              || !Number(fields[2], out var top)
              || !Number(fields[3], out var width)
              || !Number(fields[4], out var height))
            {
                continue;
            }

            yield return new KeyValuePair<string, WindowPlacementState>(
              Uri.UnescapeDataString(fields[0]),
              new WindowPlacementState { Left = left, Top = top, Width = width, Height = height });
        }
    }

    private static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    private static bool Number(string text, out double value) =>
      double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
}
