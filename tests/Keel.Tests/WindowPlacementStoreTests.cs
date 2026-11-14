using Keel.Abstractions;
using Keel.Services;

namespace Keel.Tests;

public class WindowPlacementStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "keel-tests-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void SavedState_IsReadBack()
    {
        var store = new JsonWindowPlacementStore(Path.Combine(_folder, "placements.json"));
        var state = new WindowPlacementState { Left = 120, Top = 80, Width = 640, Height = 480 };

        store.Save("inbox", state);

        var read = store.TryGet("inbox");

        Assert.NotNull(read);
        Assert.Equal(120, read!.Left);
        Assert.Equal(640, read.Width);
    }

    [Fact]
    public void UnknownId_ReturnsNull()
    {
        var store = new JsonWindowPlacementStore(Path.Combine(_folder, "placements.json"));

        Assert.Null(store.TryGet("never-saved"));
    }

    [Fact]
    public void EmptyState_IsNotSaved()
    {
        var store = new JsonWindowPlacementStore(Path.Combine(_folder, "placements.json"));

        store.Save("inbox", new WindowPlacementState());

        Assert.Null(store.TryGet("inbox"));
    }

    [Fact]
    public void UnreadableFile_DoesNotThrow()
    {
        var path = Path.Combine(_folder, "placements.json");
        _ = Directory.CreateDirectory(_folder);
        File.WriteAllText(path, "{ this is not json");

        var store = new JsonWindowPlacementStore(path);

        Assert.Null(store.TryGet("inbox"));
        store.Save("inbox", new WindowPlacementState { Left = 1, Top = 2, Width = 3, Height = 4 });
        Assert.NotNull(store.TryGet("inbox"));
    }

    [Fact]
    public void UnwritablePath_DoesNotThrow()
    {
        var file = Path.Combine(_folder, "blocking-file");
        _ = Directory.CreateDirectory(_folder);
        File.WriteAllText(file, "text");

        // A file instead of a directory: writing is impossible, but the window still has to open.
        var path = Path.Combine(file, "placements.json");
        var store = new JsonWindowPlacementStore(path);

        store.Save("inbox", new WindowPlacementState { Left = 1, Top = 2, Width = 3, Height = 4 });

        // Nothing was written, and the second instance sees it.
        Assert.Null(new JsonWindowPlacementStore(path).TryGet("inbox"));
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);

        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }
}
