using System.Text.Json.Serialization;


namespace Keel.Tests;

/// <summary>Value the settings tests keep: a record with a nested collection.</summary>
/// <param name="Theme">Name of the theme.</param>
/// <param name="Scale">Scale of the interface.</param>
/// <param name="Recent">Recently opened screens.</param>
internal sealed record TestSettings(string Theme, int Scale, string[]? Recent);

/// <summary>Source-generated context of <see cref="TestSettings"/>, the way a trimmed application passes it.</summary>
[JsonSerializable(typeof(TestSettings))]
internal sealed partial class TestSettingsContext : JsonSerializerContext;

/// <summary>
/// Behavior every <see cref="ISettingsStore"/> has to show: the file and the web stores keep the same document,
/// so they answer the same way.
/// </summary>
public abstract class SettingsStoreBehaviorTests : IDisposable
{
    private readonly List<string> _folders = [];
    private IAppStorage? _storage;

    /// <summary>Storage under the settings of this test.</summary>
    protected IAppStorage RawStorage => _storage ??= CreateRawStorage();

    /// <summary>Creates the storage the store writes into.</summary>
    /// <returns>Empty storage with its own place to keep files.</returns>
    protected abstract IAppStorage CreateRawStorage();

    /// <summary>Creates the store under test over a storage.</summary>
    /// <param name="storage">Storage the store writes into.</param>
    /// <param name="schemaVersion">Version written next to every value.</param>
    /// <param name="context">Source-generated context, or <c>null</c>.</param>
    /// <returns>Store under test.</returns>
    protected abstract ISettingsStore CreateStore(
      IAppStorage storage,
      int schemaVersion,
      JsonSerializerContext? context);

    /// <summary>Creates the store under test over the storage of this test.</summary>
    /// <param name="schemaVersion">Version written next to every value.</param>
    /// <param name="context">Source-generated context, or <c>null</c>.</param>
    /// <returns>Store under test.</returns>
    protected ISettingsStore CreateStore(int schemaVersion = 1, JsonSerializerContext? context = null) =>
      CreateStore(RawStorage, schemaVersion, context);

    /// <summary>Makes a folder path for this test; the folder itself is not created.</summary>
    /// <returns>Path under the temporary folder of the machine.</returns>
    protected string NewFolder()
    {
        var folder = Path.Combine(Path.GetTempPath(), "keel-settings-" + Guid.NewGuid().ToString("N"));
        _folders.Add(folder);

        return folder;
    }

    [Fact]
    public async Task MissingKey_GivesDefault()
    {
        var store = CreateStore();

        Assert.Null(await store.GetAsync<TestSettings>("never-written"));
        Assert.Equal(0, await store.GetAsync<int>("never-written"));
        Assert.Null(await store.GetAsync<string>("never-written"));
    }

    [Fact]
    public async Task WrittenValue_IsReadBack()
    {
        var store = CreateStore();
        var settings = new TestSettings("dark", 125, ["inbox", "chat"]);

        await store.SetAsync("ui", settings);

        var read = await store.GetAsync<TestSettings>("ui");

        Assert.NotNull(read);
        Assert.Equal("dark", read!.Theme);
        Assert.Equal(125, read.Scale);
        Assert.Equal(["inbox", "chat"], read.Recent!);
    }

    [Fact]
    public async Task Write_ReplacesPreviousValue()
    {
        var store = CreateStore();

        await store.SetAsync("ui", new TestSettings("light", 100, null));
        await store.SetAsync("ui", new TestSettings("dark", 150, null));

        Assert.Equal("dark", (await store.GetAsync<TestSettings>("ui"))!.Theme);
    }

    [Fact]
    public async Task Remove_DeletesValue()
    {
        var store = CreateStore();

        await store.SetAsync("ui", "dark");
        await store.RemoveAsync("ui");

        Assert.Null(await store.GetAsync<string>("ui"));
        Assert.DoesNotContain("settings/ui.json", await RawStorage.ListAsync(AppStorageRoot.AppData));
    }

    [Fact]
    public async Task NullValue_ReadsAsDefault()
    {
        var store = CreateStore();

        await store.SetAsync<string?>("ui", null);

        Assert.Null(await store.GetAsync<string>("ui"));
    }

    [Fact]
    public async Task BrokenJson_GivesDefaultAndCanBeOverwritten()
    {
        var store = CreateStore();
        await RawStorage.WriteTextAsync(AppStorageRoot.AppData, "settings/ui.json", "{ this is not json");

        Assert.Null(await store.GetAsync<TestSettings>("ui"));

        await store.SetAsync("ui", new TestSettings("dark", 100, null));

        Assert.Equal("dark", (await store.GetAsync<TestSettings>("ui"))!.Theme);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("{\"value\":{\"Theme\":\"dark\"}}")]
    [InlineData("{\"schema\":\"one\",\"value\":{\"Theme\":\"dark\"}}")]
    [InlineData("{\"schema\":1}")]
    [InlineData("{\"schema\":1,\"value\":\"not a settings object\"}")]
    public async Task DocumentOfUnexpectedShape_GivesDefault(string text)
    {
        var store = CreateStore();
        await RawStorage.WriteTextAsync(AppStorageRoot.AppData, "settings/ui.json", text);

        Assert.Null(await store.GetAsync<TestSettings>("ui"));
    }

    [Fact]
    public async Task DocumentOfAnotherSchemaVersion_GivesDefault()
    {
        var oldStore = CreateStore(schemaVersion: 1);
        await oldStore.SetAsync("ui", new TestSettings("dark", 100, null));

        var newStore = CreateStore(schemaVersion: 2);

        Assert.Null(await newStore.GetAsync<TestSettings>("ui"));

        await newStore.SetAsync("ui", new TestSettings("light", 200, null));

        Assert.Equal("light", (await newStore.GetAsync<TestSettings>("ui"))!.Theme);
        Assert.Null(await oldStore.GetAsync<TestSettings>("ui"));
    }

    [Fact]
    public void SchemaVersion_IsReported()
    {
        Assert.Equal(3, CreateStore(schemaVersion: 3).SchemaVersion);
        Assert.Equal(1, CreateStore().SchemaVersion);
    }

    [Fact]
    public async Task ContextOfTheApplication_IsUsed()
    {
        var store = CreateStore(schemaVersion: 1, context: TestSettingsContext.Default);

        await store.SetAsync("ui", new TestSettings("dark", 100, ["inbox"]));

        var read = await store.GetAsync<TestSettings>("ui");

        Assert.Equal("dark", read!.Theme);
        Assert.Equal(["inbox"], read.Recent!);
    }

    [Fact]
    public async Task KeyWithNestedPath_IsKeptUnderSettingsFolder()
    {
        var store = CreateStore();

        await store.SetAsync("ui/theme", "dark");

        var document = await RawStorage.ReadTextAsync(AppStorageRoot.AppData, "settings/ui/theme.json");

        Assert.NotNull(document);
        Assert.Contains("dark", document, StringComparison.Ordinal);
        Assert.Equal("dark", await store.GetAsync<string>("ui/theme"));
    }

    [Fact]
    public async Task CancelledCall_Throws()
    {
        var store = CreateStore();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(
          () => store.GetAsync<TestSettings>("ui", cancellation.Token).AsTask());
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);

        foreach (var folder in _folders)
        {
            if (!Directory.Exists(folder))
            {
                continue;
            }

            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (IOException)
            {
                // A failed assertion can leave a reader holding a document; the test result is already known.
            }
        }
    }
}
