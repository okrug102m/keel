using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Keel.Avalonia.Generators.Tests;

/// <summary>
/// The incremental contract of the property generator: a model that keeps its error arguments in a plain array
/// compares by the array instance, so an unchanged compilation looks like a new input and the file is rewritten.
/// </summary>
public class IncrementalPropertyGenerationTests
{
    /// <summary>
    /// One property generates a file, the other is reported: the second model carries its error argument in a
    /// freshly allocated array, which is the input that used to differ on every run.
    /// </summary>
    private const string Source = """
        public partial class Badge
        {
            [Keel.Attributes.StyledProperty(DefaultValue = 18d)]
            public partial double Size { get; set; }

            [Keel.Attributes.StyledProperty]
            public double Opacity { get; set; }
        }
        """;

    [Fact]
    public void EqualInputs_DoNotProduceANewOutput()
    {
        var (reasons, generated) = RunTwice(addUnrelatedFile: false);

        Assert.NotEqual(0, generated);
        Assert.All(reasons, reason => Assert.True(
          reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged,
          "The equal input produced a new output: " + reason));
    }

    /// <summary>
    /// An edit of another file changes the compilation but nothing the pipeline reads. The collected models are
    /// the same, so the file has to come back from the cache instead of being written again.
    /// </summary>
    [Fact]
    public void AnUnrelatedEdit_ReusesTheCache()
    {
        var (reasons, generated) = RunTwice(addUnrelatedFile: true);

        Assert.NotEqual(0, generated);
        Assert.All(reasons, reason => Assert.True(
          reason is IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged,
          "The unrelated file produced a new output: " + reason));
    }

    /// <summary>
    /// Runs the generator over two compilations of the same trees: the driver sees a new input, the models have
    /// nothing to report, and every output step has to come back cached.
    /// </summary>
    private static (ImmutableArray<IncrementalStepRunReason> Reasons, int Generated) RunTwice(bool addUnrelatedFile)
    {
        var trees = PropertyGeneratorHarness.Trees(Source);

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
          [new PropertyGenerator().AsSourceGenerator()],
          driverOptions: new GeneratorDriverOptions(
            IncrementalGeneratorOutputKind.None,
            trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(PropertyGeneratorHarness.Compilation(trees));

        var second = addUnrelatedFile
          ? [.. trees, CSharpSyntaxTree.ParseText("public sealed class Unrelated { public int Value { get; set; } }")]
          : trees;

        driver = driver.RunGenerators(PropertyGeneratorHarness.Compilation(second));

        var result = driver.GetRunResult().Results.Single();

        return (
          [.. result.TrackedOutputSteps
              .SelectMany(step => step.Value)
              .SelectMany(step => step.Outputs)
              .Select(output => output.Reason)],
          result.GeneratedSources.Length);
    }
}
