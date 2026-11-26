using Xunit;

namespace Keel.Generators.Tests;

/// <summary>
/// The two assembly-wide generators must not subscribe to the whole compilation: a syntax provider keeps an
/// unrelated edit from rerunning the scan.
/// </summary>
public class GeneratorPipelineTests
{
    [Fact]
    public void Generators_DoNotUseCompilationProvider()
    {
        var root = RepositoryRoot();
        var offenders = new[] { "src/Keel.Generators", "src/Keel.Avalonia.Generators" }
          .SelectMany(folder => Directory.EnumerateFiles(Path.Combine(root, folder), "*.cs", SearchOption.AllDirectories))
          .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                         && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
          .Where(file => File.ReadAllText(file).Contains("CompilationProvider", StringComparison.Ordinal))
          .Select(file => Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/'))
          .ToArray();

        Assert.True(offenders.Length == 0, "CompilationProvider is still used: " + string.Join(", ", offenders));
    }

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
