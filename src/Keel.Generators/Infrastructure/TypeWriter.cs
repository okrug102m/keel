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
    /// Validates an owner for a member generator once: a class that is not static or file-local, with every
    /// containing type partial so the generated declarations can extend the same chain.
    /// </summary>
    public static bool ValidateOwner(
      INamedTypeSymbol type,
      out DiagnosticDescriptor? error,
      out string[] arguments)
    {
        if (type.TypeKind != TypeKind.Class || type.IsStatic)
        {
            error = Diagnostics.UnsupportedOwner;
            arguments = [DisplayName(type)];

            return false;
        }

        if (type.IsFileLocal)
        {
            error = Diagnostics.FileLocalOwner;
            arguments = [DisplayName(type)];

            return false;
        }

        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (!IsPartial(current))
            {
                error = Diagnostics.ContainingTypeMustBePartial;
                arguments = [DisplayName(current)];

                return false;
            }
        }

        error = null;
        arguments = [];

        return true;
    }

    /// <summary>
    /// Whether every type in the declaration chain is partial.
    /// </summary>
    public static bool IsPartiallyDeclaredInChain(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (!IsPartial(current))
            {
                return false;
            }
        }

        return true;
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

    /// <summary>
    /// Whether a generated member of <paramref name="accessor"/> may name <paramref name="member"/>. A private
    /// member of a base type is invisible to the generated partial, so a generator must not emit its name.
    /// </summary>
    public static bool CanBeReferencedFrom(ISymbol member, INamedTypeSymbol accessor)
    {
        var owner = member.ContainingType;

        if (owner is null)
        {
            return true;
        }

        var sameAssembly = SymbolEqualityComparer.Default.Equals(
          member.ContainingAssembly,
          accessor.ContainingAssembly);

        return member.DeclaredAccessibility switch
        {
            Accessibility.Public => true,
            Accessibility.Private => SymbolEqualityComparer.Default.Equals(owner, accessor),
            Accessibility.Internal => sameAssembly || member.ContainingAssembly!.GivesAccessTo(accessor.ContainingAssembly!),
            Accessibility.ProtectedOrInternal => sameAssembly
              || IsDerivedFrom(accessor, owner)
              || member.ContainingAssembly!.GivesAccessTo(accessor.ContainingAssembly!),
            Accessibility.Protected => IsDerivedFrom(accessor, owner),
            Accessibility.ProtectedAndInternal => sameAssembly && IsDerivedFrom(accessor, owner),
            _ => false,
        };
    }

    private static bool IsDerivedFrom(INamedTypeSymbol type, INamedTypeSymbol owner)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current, owner))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Headers with <paramref name="interfaceType"/> added to the innermost declaration, unless the type already
    /// implements it. A repeated interface in a partial base list is a compile error, and a generated partial
    /// must be safe to apply to a type the application already made a contract.
    /// </summary>
    public static ImmutableArray<string> AddInterface(
      INamedTypeSymbol type,
      string interfaceType,
      ImmutableArray<string> headers)
    {
        var metadataName = interfaceType.StartsWith("global::", StringComparison.Ordinal)
          ? interfaceType.Substring("global::".Length)
          : interfaceType;

        if (type.AllInterfaces.Any(@interface => @interface.ToDisplayString() == metadataName))
        {
            return headers;
        }

        var builder = headers.ToBuilder();
        builder[builder.Count - 1] = builder[builder.Count - 1] + " : " + interfaceType;

        return builder.ToImmutable();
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

    public static string AccessibilityOf(ISymbol symbol) => symbol.DeclaredAccessibility switch
    {
        Accessibility.Public => "public",
        Accessibility.Private => "private",
        Accessibility.Protected => "protected",
        Accessibility.ProtectedOrInternal => "protected internal",
        Accessibility.ProtectedAndInternal => "private protected",
        _ => "internal",
    };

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
