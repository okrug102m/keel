using System.Reflection;
using Keel.Services;

namespace Keel.Avalonia.Tests;

/// <summary>
/// The default folders of the three stores: each one is built from the application name, and the media cache
/// lives in the local folder rather than the roaming one.
/// </summary>
public class ApplicationNameFolderTests
{
    [Fact]
    public void MediaCache_LivesInTheLocalApplicationDataFolder()
    {
        using var store = FileMediaBlobStore.CreateDefault("KeelProbe");

        Assert.Equal(
          Path.GetFullPath(Path.Combine(LocalApplicationData(), "KeelProbe", "media-cache")),
          Path.GetFullPath(store.Folder));
    }

    [Fact]
    public void WindowPlacements_LiveInTheApplicationDataFolder()
    {
        var store = JsonWindowPlacementStore.CreateDefault("KeelProbe");

        Assert.Equal(
          Path.GetFullPath(Path.Combine(ApplicationData(), "KeelProbe", "window-placements.json")),
          Path.GetFullPath(store.FilePath));
    }

    [Fact]
    public void TwoNames_DoNotShareAnyFolder()
    {
        var storage = FileAppStorage.CreateDefault("KeelOne");
        var otherStorage = FileAppStorage.CreateDefault("KeelTwo");
        using var media = FileMediaBlobStore.CreateDefault("KeelOne");
        using var otherMedia = FileMediaBlobStore.CreateDefault("KeelTwo");
        var placements = JsonWindowPlacementStore.CreateDefault("KeelOne");
        var otherPlacements = JsonWindowPlacementStore.CreateDefault("KeelTwo");

        Assert.NotEqual(storage.AppDataFolder, otherStorage.AppDataFolder);
        Assert.NotEqual(media.Folder, otherMedia.Folder);
        Assert.NotEqual(placements.FilePath, otherPlacements.FilePath);
    }

    [Fact]
    public void UnsetName_FallsBackToTheEntryAssembly()
    {
        var previous = KeelRuntime.ApplicationName;

        try
        {
            KeelRuntime.ResetApplicationName();
            var entry = Assembly.GetEntryAssembly()?.GetName().Name;

            Assert.Equal(string.IsNullOrWhiteSpace(entry) ? "Keel" : entry, KeelRuntime.ApplicationName);
        }
        finally
        {
            KeelRuntime.ApplicationName = previous;
        }
    }

    [Fact]
    public void InvalidName_IsRejectedByEveryBuilder()
    {
        Assert.Throws<ArgumentException>(() => FileAppStorage.CreateDefault("bad/name"));
        Assert.Throws<ArgumentException>(() => FileMediaBlobStore.CreateDefault("bad/name"));
        Assert.Throws<ArgumentException>(() => JsonWindowPlacementStore.CreateDefault("bad/name"));
    }

    private static string ApplicationData()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        return string.IsNullOrEmpty(folder) ? Path.GetTempPath() : folder;
    }

    private static string LocalApplicationData()
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        return string.IsNullOrEmpty(folder) ? Path.GetTempPath() : folder;
    }
}
