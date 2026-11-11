using System.Collections.Immutable;
using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Keel.Analyzers;

/// <summary>
/// Rewrites the reported construct and adds the using the replacement lives in, so the whole migration is one
/// fix-all operation.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(CommunityToolkitMigrationCodeFix))]
[Shared]
public sealed class CommunityToolkitMigrationCodeFix : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds =>
      [CommunityToolkitMigrationAnalyzer.ObservablePropertyId, CommunityToolkitMigrationAnalyzer.ObservableObjectId];

    public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);

        if (root == null)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            var title = diagnostic.Id == CommunityToolkitMigrationAnalyzer.ObservablePropertyId
              ? "Use [Observable]"
              : "Use BindableBase";

            context.RegisterCodeFix(
              CodeAction.Create(
                title,
                cancellationToken => FixAsync(context.Document, diagnostic, cancellationToken),
                diagnostic.Id),
              diagnostic);
        }
    }

    private static async Task<Document> FixAsync(Document document, Diagnostic diagnostic, CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);

        if (root == null)
        {
            return document;
        }

        var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);

        if (diagnostic.Id == CommunityToolkitMigrationAnalyzer.ObservablePropertyId)
        {
            var attribute = node.AncestorsAndSelf().OfType<AttributeSyntax>().First();
            var name = SyntaxFactory.ParseName("Observable").WithTriviaFrom(attribute.Name);

            root = root.ReplaceNode(attribute, attribute.WithName(name));
            root = AddUsing(root, "Keel.Attributes");
        }
        else
        {
            var baseType = node.AncestorsAndSelf().OfType<SimpleBaseTypeSyntax>().First();
            var type = SyntaxFactory.ParseTypeName("BindableBase").WithTriviaFrom(baseType.Type);

            root = root.ReplaceNode(baseType, baseType.WithType(type));
            root = AddUsing(root, "Keel.Models");
        }

        return document.WithSyntaxRoot(root);
    }

    private static SyntaxNode AddUsing(SyntaxNode root, string namespaceName)
    {
        if (root is not CompilationUnitSyntax unit
          || unit.Usings.Any(usingDirective => usingDirective.Name?.ToString() == namespaceName))
        {
            return root;
        }

        var directive = SyntaxFactory.UsingDirective(SyntaxFactory.ParseName(namespaceName));

        return unit.Usings.Count == 0
          ? unit.AddUsings(directive)
          : unit.InsertNodesAfter(unit.Usings.Last(), [directive]);
    }
}
