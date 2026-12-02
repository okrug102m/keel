namespace Keel.Avalonia.Tests;

/// <summary>
/// Keeps the view path free of reflection. The framework reflects in three places that have a documented
/// reason; every other file of the desktop head has to stay clean.
/// </summary>
public sealed class ReflectionGuardTests
{
    // The public API takes Assembly values, EventHook builds an event forwarder and ConfigurableApplication
    // exposes the plugin assemblies. None of them is on the view-model -> view path.
    private static readonly string[] AllowedReflectionFiles =
    [
        "src/Keel.Avalonia/Behaviors/EventHook.cs",
        "src/Keel.Avalonia/Extensions/DependencyInjection/ServiceCollectionExtensions.cs",
        "src/Keel.Avalonia/Hosting/ConfigurableApplication.cs",
    ];

    private static readonly string[] ReflectionMarkers =
    [
        "using System.Reflection",
        "System.Reflection.",
        "GetCustomAttribute",
        "Assembly.GetType",
        "Type.GetType",
        "Activator.CreateInstance",
    ];

    [Fact]
    public void DesktopHead_UsesReflectionOnlyInAllowedFiles()
    {
        var root = RepositoryRoot();
        var offenders = SourceFiles(Path.Combine(root, "src", "Keel.Avalonia"))
          .Where(file => ReflectionMarkers.Any(marker => File.ReadAllText(file).Contains(marker, StringComparison.Ordinal)))
          .Select(file => Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/'))
          .Where(file => !AllowedReflectionFiles.Contains(file, StringComparer.Ordinal))
          .ToArray();

        Assert.True(
          offenders.Length == 0,
          "Reflection appeared outside the allowed files: " + string.Join(", ", offenders));
    }

    [Fact]
    public void Source_DoesNotContainLegacyCompatibilityApis()
    {
        var root = RepositoryRoot();
        string[] legacyNames = ["ViewLocator", "UseDataTemplatesBuilderByAttributes", "IsExecuting"];

        var offenders = SourceFiles(Path.Combine(root, "src"))
          .Where(file => legacyNames.Any(name => File.ReadAllText(file).Contains(name, StringComparison.Ordinal)))
          .Select(file => Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/'))
          .ToArray();

        Assert.True(
          offenders.Length == 0,
          "A removed compatibility API is still in the source: " + string.Join(", ", offenders));
    }

    [Fact]
    public void Source_DoesNotContainObsoleteAttributes()
    {
        var root = RepositoryRoot();
        var offenders = SourceFiles(Path.Combine(root, "src"))
          .Where(file => File.ReadAllText(file).Contains("[Obsolete", StringComparison.Ordinal))
          .Select(file => Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/'))
          .ToArray();

        Assert.True(
          offenders.Length == 0,
          "An obsolete attribute is still in the source: " + string.Join(", ", offenders));
    }

    private static IEnumerable<string> SourceFiles(string folder) =>
      Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
        .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                       && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    private static string RepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Keel.sln")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("Keel.sln was not found above the test output folder.");
    }
}
