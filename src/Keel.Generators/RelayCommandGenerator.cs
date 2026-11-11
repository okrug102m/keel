using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Keel.Generators;

/// <summary>
/// Turns <c>[RelayCommand] void Start()</c> into a <c>RelayCommand</c> property <c>StartCommand</c> and
/// <c>[RelayCommand] Task RefreshAsync()</c> into an <c>AsyncRelayCommand</c> property <c>RefreshCommand</c>.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class RelayCommandGenerator : IIncrementalGenerator
{
    private const string AttributeMetadataName = "Keel.Attributes.RelayCommandAttribute";
    private const string RelayCommandType = "global::Keel.Commands.RelayCommand";
    private const string AsyncRelayCommandType = "global::Keel.Commands.AsyncRelayCommand";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var models = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                AttributeMetadataName,
                static (node, _) => node is MethodDeclarationSyntax,
                static (syntaxContext, _) => CreateModel(syntaxContext))
            .Where(static model => model is not null)
            .Collect();

        context.RegisterSourceOutput(models, static (productionContext, items) => Emit(productionContext, items!));
    }

    private static CommandModel? CreateModel(GeneratorAttributeSyntaxContext context)
    {
        if (context.TargetSymbol is not IMethodSymbol method || context.TargetNode is not MethodDeclarationSyntax syntax)
        {
            return null;
        }

        var location = syntax.Identifier.GetLocation();
        var containingType = method.ContainingType;

        if (!TypeWriter.IsPartial(containingType))
        {
            return CommandModel.Failed(Diagnostics.TypeMustBePartial, location, TypeWriter.DisplayName(containingType));
        }

        if (method.Parameters.Length != 0)
        {
            return CommandModel.Failed(Diagnostics.CommandMustBeParameterless, location, method.Name);
        }

        var isAsync = method.ReturnType.ToDisplayString() == "System.Threading.Tasks.Task";

        if (!isAsync && !method.ReturnsVoid)
        {
            return CommandModel.Failed(Diagnostics.CommandReturnType, location, method.Name, method.ReturnType.ToDisplayString());
        }

        var canExecute = context.Attributes
            .SelectMany(attribute => attribute.NamedArguments)
            .Where(argument => argument.Key == "CanExecute")
            .Select(argument => argument.Value.Value as string)
            .FirstOrDefault(value => value != null);

        var canExecuteIsMethod = false;

        if (canExecute != null)
        {
            var member = FindMember(containingType, canExecute);
            var isBoolMethod = member is IMethodSymbol canExecuteMethod && canExecuteMethod.Parameters.Length == 0 && canExecuteMethod.ReturnType.SpecialType == SpecialType.System_Boolean;
            var isBoolValue = member is IPropertySymbol property && property.Type.SpecialType == SpecialType.System_Boolean
                || member is IFieldSymbol field && field.Type.SpecialType == SpecialType.System_Boolean;

            if (!isBoolMethod && !isBoolValue)
            {
                return CommandModel.Failed(Diagnostics.CanExecuteMember, location, canExecute);
            }

            canExecuteIsMethod = isBoolMethod;
        }

        return new CommandModel(
            Namespace: containingType.ContainingNamespace.IsGlobalNamespace
                ? null
                : containingType.ContainingNamespace.ToDisplayString(),
            Headers: TypeWriter.Headers(containingType),
            TypeName: TypeWriter.DisplayName(containingType),
            MethodName: method.Name,
            CommandName: CommandNameFor(method.Name),
            IsAsync: isAsync,
            CanExecute: canExecute,
            CanExecuteIsMethod: canExecuteIsMethod,
            Location: location,
            Error: null,
            ErrorArgument: null,
            ErrorDetail: null);
    }

    private static ISymbol? FindMember(INamedTypeSymbol type, string name)
    {
        for (var current = type; current != null; current = current.BaseType)
        {
            var member = current.GetMembers(name).FirstOrDefault();
            if (member != null)
            {
                return member;
            }
        }

        return null;
    }

    private static string CommandNameFor(string methodName)
    {
        var name = methodName.EndsWith("Async", System.StringComparison.Ordinal) && methodName.Length > "Async".Length
            ? methodName.Substring(0, methodName.Length - "Async".Length)
            : methodName;

        return name + "Command";
    }

    private static void Emit(SourceProductionContext context, ImmutableArray<CommandModel> models)
    {
        foreach (var model in models)
        {
            if (model.Error != null)
            {
                context.ReportDiagnostic(Diagnostic.Create(model.Error, model.Location, model.ErrorArgument, model.ErrorDetail));
                continue;
            }

            var commandType = model.IsAsync ? AsyncRelayCommandType : RelayCommandType;
            var fieldName = "_" + char.ToLowerInvariant(model.CommandName[0]) + model.CommandName.Substring(1);
            var canExecute = model.CanExecute == null
                ? null
                : model.CanExecuteIsMethod ? model.CanExecute : "() => " + model.CanExecute;
            var arguments = canExecute == null ? model.MethodName : model.MethodName + ", " + canExecute;

            var source = new StringBuilder();
            source.AppendLine("// <auto-generated/>");
            source.AppendLine("#nullable enable");
            source.AppendLine();

            if (model.Namespace != null)
            {
                source.Append("namespace ").Append(model.Namespace).AppendLine(";");
                source.AppendLine();
            }

            foreach (var header in model.Headers)
            {
                source.Append(header).AppendLine();
                source.AppendLine("{");
            }

            source.Append("    private ").Append(commandType).Append("? ").Append(fieldName).AppendLine(";");
            source.AppendLine();
            source.Append("    public ").Append(commandType).Append(' ').Append(model.CommandName).Append(" => ")
                .Append(fieldName).Append(" ??= new ").Append(commandType).Append('(').Append(arguments).AppendLine(");");

            for (var index = 0; index < model.Headers.Length; index++)
            {
                source.AppendLine("}");
            }

            var hintName = model.TypeName.Replace('<', '_').Replace('>', '_') + "." + model.CommandName + ".g.cs";
            context.AddSource(hintName, SourceText.From(source.ToString(), Encoding.UTF8));
        }
    }

    /// <summary>
    /// Everything the emitter needs, or a diagnostic when the method is not supported.
    /// </summary>
    internal sealed record CommandModel(
        string? Namespace,
        ImmutableArray<string> Headers,
        string TypeName,
        string MethodName,
        string CommandName,
        bool IsAsync,
        string? CanExecute,
        bool CanExecuteIsMethod,
        Location? Location,
        DiagnosticDescriptor? Error,
        string? ErrorArgument,
        string? ErrorDetail)
    {
        public static CommandModel Failed(DiagnosticDescriptor error, Location? location, string argument, string? detail = null)
        {
            return new CommandModel(null, ImmutableArray<string>.Empty, string.Empty, string.Empty, string.Empty, false, null, false, location, error, argument, detail);
        }
    }
}
