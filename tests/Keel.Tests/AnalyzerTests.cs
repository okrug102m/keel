using System.Collections.Immutable;
using Keel.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace Keel.Tests;

public class AnalyzerTests
{
    [Fact]
    public async Task Analyzer_ReportsObservablePropertyAndObservableObject()
    {
        var diagnostics = await AnalyzeAsync(Sample);

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == CommunityToolkitMigrationAnalyzer.ObservablePropertyId);
        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == CommunityToolkitMigrationAnalyzer.ObservableObjectId);
    }

    [Fact]
    public async Task CodeFix_RewritesBothConstructsAndAddsTheUsings()
    {
        var fixedText = (await FixAllAsync(Sample)).ToString();

        Assert.True(fixedText.Contains("using Keel.Attributes;", StringComparison.Ordinal), fixedText);
        Assert.True(fixedText.Contains("using Keel.Models;", StringComparison.Ordinal), fixedText);
        Assert.True(fixedText.Contains("[Observable]", StringComparison.Ordinal), fixedText);
        Assert.True(fixedText.Contains(": BindableBase", StringComparison.Ordinal), fixedText);
        Assert.DoesNotContain("[ObservableProperty]", fixedText, StringComparison.Ordinal);
    }

    private const string Sample = """
using CommunityToolkit.Mvvm.ComponentModel;

namespace Sample;

public partial class ViewModel : ObservableObject
{
    [ObservableProperty]
    private int count;
}
""";

    private static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string source)
    {
        using var workspace = CreateWorkspace();
        var document = CreateDocument(workspace, source);
        var compilation = await document.Project.GetCompilationAsync();

        return await compilation!
          .WithAnalyzers([new CommunityToolkitMigrationAnalyzer()])
          .GetAnalyzerDiagnosticsAsync();
    }

    private static async Task<SourceText> FixAllAsync(string source)
    {
        using var workspace = CreateWorkspace();
        var document = CreateDocument(workspace, source);
        var fixProvider = new CommunityToolkitMigrationCodeFix();
        var applied = 0;

        while (applied < 10)
        {
            var compilation = await document.Project.GetCompilationAsync();
            var diagnostics = await compilation!
              .WithAnalyzers([new CommunityToolkitMigrationAnalyzer()])
              .GetAnalyzerDiagnosticsAsync();

            if (diagnostics.IsEmpty)
            {
                break;
            }

            var actions = new List<CodeAction>();
            var context = new CodeFixContext(
              document,
              diagnostics[0],
              (action, _) => actions.Add(action),
              CancellationToken.None);

            await fixProvider.RegisterCodeFixesAsync(context);
            Assert.NotEmpty(actions);

            var operations = await actions[0].GetOperationsAsync(CancellationToken.None);
            var changes = operations.OfType<ApplyChangesOperation>().Single();

            document = changes.ChangedSolution.GetDocument(document.Id)!;
            applied++;
        }

        Assert.True(applied > 0);

        return await document.GetTextAsync();
    }

    private static AdhocWorkspace CreateWorkspace() => new();

    private static Document CreateDocument(AdhocWorkspace workspace, string source)
    {
        var project = workspace
          .AddProject("Sample", LanguageNames.CSharp)
          .WithCompilationOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        return project.AddDocument("Sample.cs", SourceText.From(source));
    }
}
