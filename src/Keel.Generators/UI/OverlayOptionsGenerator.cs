using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using Keel.Generators.Infrastructure;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Keel.Generators.UI;

/// <summary>
/// Turns <c>[Overlay(...)]</c> into an <c>IOverlayOptionsSource</c> implementation, so
/// <c>ShowAsync(viewModel)</c> opens the overlay with the options declared once on the type instead of at
/// every call site.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class OverlayOptionsGenerator : IIncrementalGenerator
{
    private const string AttributeMetadataName = "Keel.Attributes.OverlayAttribute";
    private const string OptionsSourceType = "global::Keel.Abstractions.Models.IOverlayOptionsSource";
    private const string OptionsType = "global::Keel.Models.Overlays.OverlayOptions";
    private const string PlacementType = "global::Keel.Models.Overlays.OverlayPlacement";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var models = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                AttributeMetadataName,
                static (node, _) => node is ClassDeclarationSyntax,
                static (syntaxContext, _) => CreateModel(syntaxContext))
            .Where(static model => model is not null)
            .Collect();

        context.RegisterSourceOutput(models, static (productionContext, items) => Emit(productionContext, items!));
    }

    private static OverlayModel? CreateModel(GeneratorAttributeSyntaxContext context)
    {
        if (context.TargetSymbol is not INamedTypeSymbol type || context.TargetNode is not ClassDeclarationSyntax syntax)
        {
            return null;
        }

        var location = syntax.Identifier.GetLocation();

        if (!TypeWriter.IsPartial(type))
        {
            return OverlayModel.Failed(Diagnostics.OverlayTypeMustBePartial, location, TypeWriter.DisplayName(type));
        }

        if (!TypeWriter.ValidateOwner(type, out var ownerError, out var ownerArguments))
        {
            return OverlayModel.Failed(ownerError!, location, ownerArguments);
        }

        // A partial declaration adds the interface to the type: the base class and the modifiers stay in the
        // application's declaration, and the generator adds only the contract and its implementation.
        var headers = TypeWriter.AddInterface(type, OptionsSourceType, TypeWriter.Headers(type));

        List<string> arguments = [];

        foreach (var argument in context.Attributes[0].NamedArguments)
        {
            var text = Argument(argument.Key, argument.Value);

            if (text is not null)
            {
                arguments.Add(text);
            }
        }

        return new OverlayModel(
            Namespace: type.ContainingNamespace.IsGlobalNamespace ? null : type.ContainingNamespace.ToDisplayString(),
            Headers: headers,
            TypeName: TypeWriter.DisplayName(type),
            Arguments: arguments.ToImmutableArray(),
            EmitOptions: type.GetMembers("Options").Length == 0,
            Location: location,
            Error: null,
            ErrorArguments: ImmutableArray<string>.Empty);
    }

    /// <summary>
    /// One property of <c>OverlayOptions</c>; unknown arguments and the members the generator does not map
    /// are skipped, so a future member of the attribute does not break the build.
    /// </summary>
    private static string? Argument(string name, TypedConstant value)
    {
        return name switch
        {
            "Placement" => "Placement = " + PlacementType + "." + EnumMemberName(value),
            "Modal" => Boolean(name, value),
            "CloseOnEscape" => Boolean(name, value),
            "CloseOnClickOutside" => Boolean(name, value),
            "Draggable" => Boolean(name, value),
            "TopMost" => Boolean(name, value),
            "IgnoreSafeArea" => Boolean(name, value),
            "Width" => Number(name, value),
            "Height" => Number(name, value),
            "Inset" => Number(name, value),
            _ => null,
        };
    }

    private static string Boolean(string name, TypedConstant value)
    {
        return name + " = " + (value.Value is true ? "true" : "false");
    }

    private static string? Number(string name, TypedConstant value)
    {
        // NaN in the attribute means the size is not set: the property stays out of the initializer as null.
        return value.Value is double number && !double.IsNaN(number)
          ? name + " = " + number.ToString("R", CultureInfo.InvariantCulture)
          : null;
    }

    private static string EnumMemberName(TypedConstant value)
    {
        if (value.Type is not INamedTypeSymbol enumType)
        {
            return "Center";
        }

        foreach (var field in enumType.GetMembers().OfType<IFieldSymbol>())
        {
            if (field.HasConstantValue && Equals(field.ConstantValue, value.Value))
            {
                return field.Name;
            }
        }

        return "Center";
    }

    private static void Emit(SourceProductionContext context, ImmutableArray<OverlayModel?> models)
    {
        foreach (var model in models)
        {
            if (model is null)
            {
                continue;
            }

            if (model.Error is not null)
            {
                context.ReportDiagnostic(Diagnostic.Create(model.Error, model.Location, model.ErrorArguments.ToArray()));
                continue;
            }

            var source = new StringBuilder();
            source.AppendLine("// <auto-generated/>");
            source.AppendLine("#nullable enable");
            source.AppendLine();
            WriteTypeOpening(source, model.Namespace, model.Headers);

            if (!model.EmitOptions)
            {
                WriteTypeClosing(source, model.Headers.Count);
                var existingHint = model.TypeName.Replace('<', '_').Replace('>', '_') + ".OverlayOptions.g.cs";
                context.AddSource(existingHint, SourceText.From(source.ToString(), Encoding.UTF8));
                continue;
            }
            source.Append("    public ").Append(OptionsType).Append(" Options => new()");

            if (model.Arguments.Count > 0)
            {
                source.Append(" { ").Append(string.Join(", ", model.Arguments)).Append(" }");
            }

            source.AppendLine(";");
            WriteTypeClosing(source, model.Headers.Count);

            var hintName = model.TypeName.Replace('<', '_').Replace('>', '_') + ".OverlayOptions.g.cs";
            context.AddSource(hintName, SourceText.From(source.ToString(), Encoding.UTF8));
        }
    }

    private static void WriteTypeOpening(StringBuilder source, string? @namespace, EquatableArray<string> headers)
    {
        if (@namespace is not null)
        {
            source.Append("namespace ").Append(@namespace).AppendLine(";");
            source.AppendLine();
        }

        foreach (var header in headers)
        {
            source.Append(header).AppendLine();
            source.AppendLine("{");
        }
    }

    private static void WriteTypeClosing(StringBuilder source, int depth)
    {
        for (var index = 0; index < depth; index++)
        {
            source.AppendLine("}");
        }
    }

    /// <summary>
    /// Everything the emitter needs, or a diagnostic when the type cannot carry the generated options.
    /// </summary>
    internal sealed record OverlayModel(
        string? Namespace,
        EquatableArray<string> Headers,
        string TypeName,
        EquatableArray<string> Arguments,
        bool EmitOptions,
        LocationRef Location,
        DiagnosticDescriptor? Error,
        EquatableArray<string> ErrorArguments)
    {
        public static OverlayModel Failed(DiagnosticDescriptor error, Location? location, params string[] arguments)
        {
            return new OverlayModel(
                null,
                ImmutableArray<string>.Empty,
                string.Empty,
                ImmutableArray<string>.Empty,
                false,
                location,
                error,
                arguments.ToImmutableArray());
        }
    }
}
