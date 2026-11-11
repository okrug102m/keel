using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Keel.Analyzers;

/// <summary>
/// Points at the two CommunityToolkit.Mvvm constructs whose Keel replacement has a different name. Everything
/// else — <c>[RelayCommand]</c>, <c>[NotifyPropertyChangedFor]</c>, the hook names — keeps its name, so only
/// these two need a rewrite.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class CommunityToolkitMigrationAnalyzer : DiagnosticAnalyzer
{
    public const string ObservablePropertyId = "KEEL100";

    public const string ObservableObjectId = "KEEL101";

    private static readonly DiagnosticDescriptor ObservablePropertyRule = new(
      id: ObservablePropertyId,
      title: "CommunityToolkit attribute",
      messageFormat: "'[ObservableProperty]' is replaced by '[Observable]' from Keel.Attributes",
      category: "Migration",
      defaultSeverity: DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "Keel generates the property from the field as well, so the field stays and only the attribute changes.");

    private static readonly DiagnosticDescriptor ObservableObjectRule = new(
      id: ObservableObjectId,
      title: "CommunityToolkit base class",
      messageFormat: "'ObservableObject' is replaced by 'BindableBase' from Keel.Models",
      category: "Migration",
      defaultSeverity: DiagnosticSeverity.Warning,
      isEnabledByDefault: true,
      description: "BindableBase implements the same notifications and additionally raises PropertyChanging.");

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [ObservablePropertyRule, ObservableObjectRule];

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSyntaxNodeAction(AnalyzeAttribute, SyntaxKind.Attribute);
        context.RegisterSyntaxNodeAction(AnalyzeBaseType, SyntaxKind.SimpleBaseType);
    }

    private static void AnalyzeAttribute(SyntaxNodeAnalysisContext context)
    {
        var attribute = (AttributeSyntax)context.Node;

        if (SimpleName(attribute.Name) is "ObservableProperty" or "ObservablePropertyAttribute")
        {
            context.ReportDiagnostic(Diagnostic.Create(ObservablePropertyRule, attribute.GetLocation()));
        }
    }

    private static void AnalyzeBaseType(SyntaxNodeAnalysisContext context)
    {
        var baseType = (SimpleBaseTypeSyntax)context.Node;

        if (SimpleName(baseType.Type) == "ObservableObject")
        {
            context.ReportDiagnostic(Diagnostic.Create(ObservableObjectRule, baseType.GetLocation()));
        }
    }

    private static string SimpleName(TypeSyntax type)
    {
        return type switch
        {
            QualifiedNameSyntax qualified => qualified.Right.Identifier.ValueText,
            AliasQualifiedNameSyntax alias => alias.Name.Identifier.ValueText,
            SimpleNameSyntax simple => simple.Identifier.ValueText,
            _ => type.ToString(),
        };
    }
}
