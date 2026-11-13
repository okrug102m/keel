using Xunit;

namespace Keel.Generators.Tests;

public class PublishesGeneratorTests
{
    [Fact]
    public void Command_PublishesAfterASuccessfulRun()
    {
        const string source = """
            using Keel.Attributes;
            using Keel.Models;

            namespace Sample;

            public sealed record Saved;

            public sealed partial class Screen : ManagedObject
            {
                [Command]
                [Publishes(typeof(Saved))]
                private void Save()
                {
                }
            }
            """;

        var text = GeneratorHarness.Generate(source, new CommandGenerator());

        Assert.Contains("new global::Sample.Saved()", text);
        Assert.Contains("Services.GetService", text);
    }

    [Fact]
    public void GeneratedCommand_Compiles()
    {
        const string source = """
            using System.Threading;
            using System.Threading.Tasks;
            using Keel.Attributes;
            using Keel.Models;

            namespace Sample;

            public sealed record Saved;

            public sealed partial class Screen : ManagedObject
            {
                [Command]
                [Publishes(typeof(Saved))]
                private void Save()
                {
                }

                [Command]
                [Publishes(typeof(Saved))]
                private Task ReloadAsync(CancellationToken cancellationToken) => Task.CompletedTask;
            }
            """;

        var diagnostics = GeneratorHarness.Compile(source, new CommandGenerator());

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void TypeWithoutManagedObject_ReportsKeel018()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public sealed record Saved;

            public sealed partial class Screen
            {
                [Command]
                [Publishes(typeof(Saved))]
                private void Save()
                {
                }
            }
            """;

        var diagnostics = GeneratorHarness.Compile(source, new CommandGenerator());

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "KEEL018");
    }
}
