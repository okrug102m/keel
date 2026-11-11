using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Keel.Generators;

/// <summary>
/// Builds the partial declarations that wrap generated members.
/// </summary>
internal static class TypeWriter
{
    public static bool IsPartial(INamedTypeSymbol type)
    {
        return type.DeclaringSyntaxReferences
            .Select(reference => reference.GetSyntax())
            .OfType<TypeDeclarationSyntax>()
            .Any(syntax => syntax.Modifiers.Any(SyntaxKind.PartialKeyword));
    }

    /// <summary>
    /// Declaration headers from the outermost type to the innermost one.
    /// </summary>
    public static ImmutableArray<string> Headers(INamedTypeSymbol type)
    {
        var headers = new List<string>();

        for (var current = type; current != null; current = current.ContainingType)
        {
            headers.Insert(0, Header(current));
        }

        return headers.ToImmutableArray();
    }

    public static bool HasSetProperty(INamedTypeSymbol type)
    {
        for (var current = type; current != null; current = current.BaseType)
        {
            if (current.GetMembers("SetProperty").OfType<IMethodSymbol>().Any(method => method.Parameters.Length >= 2))
            {
                return true;
            }
        }

        return false;
    }

    public static string DisplayName(INamedTypeSymbol type)
    {
        return type.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat);
    }

    private static string Header(INamedTypeSymbol type)
    {
        var accessibility = type.DeclaredAccessibility switch
        {
            Accessibility.Public => "public",
            Accessibility.Private => "private",
            Accessibility.Protected => "protected",
            Accessibility.ProtectedOrInternal => "protected internal",
            Accessibility.ProtectedAndInternal => "private protected",
            _ => "internal",
        };

        var kind = type.TypeKind switch
        {
            TypeKind.Struct => type.IsRecord ? "record struct" : "struct",
            TypeKind.Interface => "interface",
            _ => type.IsRecord ? "record" : "class",
        };

        var typeParameters = type.TypeParameters.Length == 0
            ? string.Empty
            : "<" + string.Join(", ", type.TypeParameters.Select(parameter => parameter.Name)) + ">";

        return $"{accessibility} partial {kind} {type.Name}{typeParameters}";
    }
}
