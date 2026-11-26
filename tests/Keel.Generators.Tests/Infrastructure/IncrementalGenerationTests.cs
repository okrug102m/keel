using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Keel.Generators.Tests;

/// <summary>
/// The incremental contract: a pipeline step whose input equals the previous one must not run the emitter again.
/// A model that keeps its members in an <c>ImmutableArray</c> compares by the array instance, so every
/// compilation — even one that changed nothing — looked like a new input and rewrote every generated file.
/// </summary>
public class IncrementalGenerationTests
{
    [Fact]
    public void EqualInputs_DoNotProduceANewOutput()
    {
        List<string> problems = [];

        foreach (var (name, generator, source) in Pipelines())
        {
            var (reasons, generated) = RunTwice(source, generator);

            if (generated == 0)
            {
                problems.Add(name + ": generated nothing, so the check proves nothing");
                continue;
            }

            var rerun = reasons
              .Where(reason => reason is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged))
              .Select(reason => reason.ToString())
              .ToArray();

            if (rerun.Length > 0)
            {
                problems.Add(name + ": the equal input produced a new output (" + string.Join(", ", rerun) + ")");
            }
        }

        Assert.Empty(problems);
    }

    /// <summary>
    /// The case an edit of another file creates: the compilation changes, nothing the pipeline reads changed, so
    /// the generated files have to come back from the cache. A step that compares a collection by the array
    /// instance fails this check while passing the equal-input one: it sees a new array and emits again.
    /// </summary>
    [Fact]
    public void AnUnrelatedEdit_ReusesTheCache()
    {
        List<string> problems = [];

        foreach (var (name, generator, source) in Pipelines())
        {
            var (reasons, before, after) = RunWithAnUnrelatedFile(source, generator);

            if (before.Length == 0)
            {
                problems.Add(name + ": generated nothing, so the check proves nothing");
                continue;
            }

            if (before != after)
            {
                problems.Add(name + ": the unrelated file changed the generated text");
                continue;
            }

            var rerun = reasons
              .Where(reason => reason is not (IncrementalStepRunReason.Cached or IncrementalStepRunReason.Unchanged))
              .Select(reason => reason.ToString())
              .ToArray();

            if (rerun.Length > 0)
            {
                problems.Add(name + ": the unrelated file produced a new output (" + string.Join(", ", rerun) + ")");
            }
        }

        Assert.Empty(problems);
    }

    /// <summary>
    /// The assembly scan is the expensive part of the registration and validation pipelines. An edit of an
    /// unrelated file must leave every step of those two pipelines cached, not only the output step.
    /// </summary>
    [Fact]
    public void AnUnrelatedEdit_DoesNotRerunTheAssemblyScan()
    {
        List<string> problems = [];

        foreach (var (name, generator, source) in Pipelines().Where(pipeline => pipeline.Name is "registration" or "validation plan"))
        {
            var (steps, before, after) = RunWithAnUnrelatedFileSteps(source, generator);

            if (before.Length == 0 || before != after)
            {
                problems.Add(name + ": the unrelated file changed the result");
                continue;
            }

            var rerun = steps
              .Where(step => step.Reason is IncrementalStepRunReason.Modified or IncrementalStepRunReason.New)
              // The reference list is a cheap provider and a new Compilation instance recreates its array.
              .Where(step => !step.Name.StartsWith("MetadataReferences", StringComparison.Ordinal))
              .Select(step => step.Name)
              .Distinct(StringComparer.Ordinal)
              .ToArray();

            if (rerun.Length > 0)
            {
                problems.Add(name + ": the unrelated file reran " + string.Join(", ", rerun));
            }
        }

        Assert.Empty(problems);
    }

    /// <summary>
    /// The other half of the contract: the cache must not be so eager that a real edit goes unnoticed.
    /// </summary>
    [Fact]
    public void AChangedInput_ProducesANewOutput()
    {
        List<string> problems = [];

        foreach (var (name, generator, before, after) in Changes())
        {
            var (reasons, beforeText, afterText) = RunEdited(generator, before, after);

            if (beforeText == afterText)
            {
                problems.Add(name + ": the changed input emitted the same text");
                continue;
            }

            if (!reasons.Any(reason => reason is IncrementalStepRunReason.Modified or IncrementalStepRunReason.New))
            {
                problems.Add(name + ": the changed input produced no new output");
            }
        }

        Assert.Empty(problems);
    }

    private static IEnumerable<(string Name, IIncrementalGenerator Generator, string Before, string After)> Changes()
    {
        const string registration = """
            namespace Sample;

            public sealed class Screen : Keel.ViewModels.ViewModel
            {
            }
            """;

        const string validation = """
            using System.ComponentModel.DataAnnotations;
            using Keel.Models.Validation;

            namespace Sample;

            public partial class FormViewModel : ValidatableBase
            {
                [Range(1, 10)]
                public int Quantity { get; set; }
            }
            """;

        const string observable = """
            namespace Sample;

            public partial class Screen : Keel.Models.Common.BindableBase
            {
                [Observable]
                private string _query = string.Empty;
            }
            """;

        return
        [
            ("registration", new RegistrationGenerator(), registration, registration + """

                public sealed class Another : Keel.ViewModels.ViewModel
                {
                }
                """),
            ("validation plan", new ValidationPlanGenerator(), validation, validation.Replace("[Range(1, 10)]", "[Range(1, 20)]", StringComparison.Ordinal)),
            ("observable property", new ObservablePropertyGenerator(), observable, observable.Replace("_query", "_term", StringComparison.Ordinal)),
        ];
    }

    private static (ImmutableArray<IncrementalStepRunReason> Reasons, string Before, string After) RunEdited(
      IIncrementalGenerator generator,
      string before,
      string after)
    {
        GeneratorDriver driver = CSharpGeneratorDriver.Create(
          [generator.AsSourceGenerator()],
          driverOptions: new GeneratorDriverOptions(
            IncrementalGeneratorOutputKind.None,
            trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(GeneratorHarness.Compilation(GeneratorHarness.Parse(before)));
        var beforeText = Text(driver.GetRunResult());

        driver = driver.RunGenerators(GeneratorHarness.Compilation(GeneratorHarness.Parse(after)));
        var result = driver.GetRunResult();

        return (
          [.. result.Results
              .SelectMany(run => run.TrackedOutputSteps)
              .SelectMany(step => step.Value)
              .SelectMany(step => step.Outputs)
              .Select(output => output.Reason)],
          beforeText,
          Text(result));
    }

    private static string Text(GeneratorDriverRunResult result)
    {
        return string.Join("\n", result.Results.SelectMany(run => run.GeneratedSources).Select(source => source.SourceText.ToString()));
    }

    /// <summary>
    /// Runs the generator over two compilations of the same tree: the driver sees a new input, the models have
    /// nothing to report, and every output step has to come back cached.
    /// </summary>
    private static (ImmutableArray<IncrementalStepRunReason> Reasons, int Generated) RunTwice(
      string source,
      IIncrementalGenerator generator)
    {
        var tree = GeneratorHarness.Parse(source);

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
          [generator.AsSourceGenerator()],
          driverOptions: new GeneratorDriverOptions(
            IncrementalGeneratorOutputKind.None,
            trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(GeneratorHarness.Compilation(tree));
        driver = driver.RunGenerators(GeneratorHarness.Compilation(tree));

        var result = driver.GetRunResult().Results.Single();

        return (
          [.. result.TrackedOutputSteps.SelectMany(step => step.Value).SelectMany(step => step.Outputs).Select(output => output.Reason)],
          result.GeneratedSources.Length);
    }

    /// <summary>
    /// Runs the generator over the same tree twice, the second time with one more file in the compilation that no
    /// pipeline reads: the module the cache has to survive an ordinary edit of another file.
    /// </summary>
    private static (ImmutableArray<IncrementalStepRunReason> Reasons, string Before, string After) RunWithAnUnrelatedFile(
      string source,
      IIncrementalGenerator generator)
    {
        var tree = GeneratorHarness.Parse(source);
        var unrelated = CSharpSyntaxTree.ParseText("namespace Sample;\n\npublic sealed class Unrelated\n{\n    public int Value { get; set; }\n}\n");

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
          [generator.AsSourceGenerator()],
          driverOptions: new GeneratorDriverOptions(
            IncrementalGeneratorOutputKind.None,
            trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(GeneratorHarness.Compilation(tree));
        var before = Text(driver.GetRunResult());

        driver = driver.RunGenerators(GeneratorHarness.Compilation(tree, unrelated));
        var result = driver.GetRunResult();

        return (
          [.. result.Results
              .SelectMany(run => run.TrackedOutputSteps)
              .SelectMany(step => step.Value)
              .SelectMany(step => step.Outputs)
              .Select(output => output.Reason)],
          before,
          Text(result));
    }

    private static (ImmutableArray<(string Name, IncrementalStepRunReason Reason)> Steps, string Before, string After) RunWithAnUnrelatedFileSteps(
      string source,
      IIncrementalGenerator generator)
    {
        var tree = GeneratorHarness.Parse(source);
        var unrelated = CSharpSyntaxTree.ParseText("namespace Sample;\n\npublic sealed class Unrelated\n{\n    public int Value { get; set; }\n}\n");

        GeneratorDriver driver = CSharpGeneratorDriver.Create(
          [generator.AsSourceGenerator()],
          driverOptions: new GeneratorDriverOptions(
            IncrementalGeneratorOutputKind.None,
            trackIncrementalGeneratorSteps: true));

        driver = driver.RunGenerators(GeneratorHarness.Compilation(tree));
        var before = Text(driver.GetRunResult());

        driver = driver.RunGenerators(GeneratorHarness.Compilation(tree, unrelated));
        var result = driver.GetRunResult();

        return (
          [.. result.Results
              .SelectMany(run => run.TrackedSteps)
              .SelectMany(step => step.Value.SelectMany(run => run.Outputs).Select(output => (step.Key, output.Reason)))],
          before,
          Text(result));
    }

    private static IEnumerable<(string Name, IIncrementalGenerator Generator, string Source)> Pipelines()
    {
        return
        [
            ("observable property", new ObservablePropertyGenerator(), """
                namespace Sample;

                public partial class Screen : Keel.Models.Common.BindableBase
                {
                    [Observable]
                    [Notifies(nameof(IsEmpty))]
                    private string _query = string.Empty;

                    public bool IsEmpty => Query.Length == 0;
                }
                """),
            ("command", new CommandGenerator(), """
                namespace Sample;

                public partial class Screen : Keel.Models.Common.BindableBase
                {
                    [Command]
                    private void React(string emoji) { }
                }
                """),
            ("dependent notifications", new DependentNotificationsGenerator(), """
                namespace Sample;

                public partial class Screen : Keel.Models.Common.BindableBase
                {
                    [Observable]
                    private string _query = string.Empty;

                    [DependsOn(nameof(Query))]
                    public bool IsEmpty => Query.Length == 0;
                }
                """),
            ("message handler", new MessageHandlerGenerator(), """
                namespace Sample;

                public sealed record Signal;

                public sealed partial class Listener
                {
                    [MessageHandler]
                    private void OnSignal(Signal message) { }
                }
                """),
            ("registration", new RegistrationGenerator(), """
                namespace Sample;

                public sealed class Screen : Keel.ViewModels.ViewModel
                {
                }
                """),
            ("validation plan", new ValidationPlanGenerator(), """
                using System.ComponentModel.DataAnnotations;
                using Keel.Models.Validation;

                namespace Sample;

                public partial class FormViewModel : ValidatableBase
                {
                    [Range(1, 10)]
                    public int Quantity { get; set; }
                }
                """),
            ("accessible names", new AccessibleNamesGenerator(), """
                namespace Sample;

                public partial class Screen
                {
                    [Accessible("Query")]
                    public string? Search { get; set; }
                }
                """),
            ("design data", new DesignDataGenerator(), """
                namespace Sample;

                [DesignData(nameof(CreateDesign))]
                public sealed partial class InboxViewModel
                {
                    public static InboxViewModel CreateDesign() => new();
                }
                """),
            ("overlay options", new OverlayOptionsGenerator(), """
                using Keel.Abstractions.Models;
                using Keel.Models.Overlays;

                namespace Sample;

                [Overlay(Placement = OverlayPlacement.BottomRight, Width = 220)]
                public sealed partial class CallViewModel
                {
                }
                """),
        ];
    }
}
