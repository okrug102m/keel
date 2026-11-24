using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Keel.Generators.Infrastructure;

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
        List<string> headers = [];

        for (var current = type; current is not null; current = current.ContainingType)
        {
            headers.Insert(0, Header(current));
        }

        return headers.ToImmutableArray();
    }

    public static bool HasSetProperty(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.BaseType)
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

    /// <summary>
    /// Name of the command property generated for a <c>[Command]</c> method.
    /// </summary>
    public static string CommandNameFor(string methodName)
    {
        const string asyncSuffix = "Async";

        var name = methodName.EndsWith(asyncSuffix, StringComparison.Ordinal) && methodName.Length > asyncSuffix.Length
            ? methodName.Substring(0, methodName.Length - asyncSuffix.Length)
            : methodName;

        return name + "Command";
    }

    /// <summary>
    /// Name of the property generated for an <c>[Observable]</c> field: the name without the <c>_</c> or
    /// <c>m_</c> prefix, with the first letter upper-cased.
    /// </summary>
    public static string PropertyNameFor(string fieldName)
    {
        const string underscorePrefix = "_";
        const string memberPrefix = "m_";

        var name = fieldName;

        if (name.StartsWith(underscorePrefix, StringComparison.Ordinal))
        {
            name = name.Substring(underscorePrefix.Length);
        }
        else if (name.StartsWith(memberPrefix, StringComparison.Ordinal))
        {
            name = name.Substring(memberPrefix.Length);
        }

        return name.Length == 0
            ? name
            : char.ToUpperInvariant(name[0]) + name.Substring(1);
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

        // A static class is abstract and sealed at the same time, and a partial declaration that disagrees
        // with the application's one does not compile, so the modifiers are repeated.
        var modifiers = type.IsStatic
            ? "static "
            : Members(type);

        return $"{accessibility} {modifiers}partial {kind} {type.Name}{typeParameters}";
    }

    private static string Members(INamedTypeSymbol type)
    {
        if (type.TypeKind != TypeKind.Class)
        {
            return string.Empty;
        }

        return (type.IsAbstract ? "abstract " : string.Empty) + (type.IsSealed ? "sealed " : string.Empty);
    }
}
