using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Keel.Generators;

/// <summary>
/// Turns <c>[RelayCommand]</c> methods into command properties: a method that returns nothing becomes a
/// <c>RelayCommand</c> (or <c>RelayCommand&lt;T&gt;</c> when it takes a parameter), a method that returns a
/// task becomes an <c>AsyncRelayCommand</c> of the same shape.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class RelayCommandGenerator : IIncrementalGenerator
{
    private const string AttributeMetadataName = "Keel.Attributes.RelayCommandAttribute";
    private const string RelayCommandType = "global::Keel.Commands.RelayCommand";
    private const string AsyncRelayCommandType = "global::Keel.Commands.AsyncRelayCommand";

    private static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.FullyQualifiedFormat
        .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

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

        var parameters = method.Parameters;
        var hasCancellationToken = parameters.Length > 0 && IsCancellationToken(parameters[parameters.Length - 1].Type);
        var argumentCount = hasCancellationToken ? parameters.Length - 1 : parameters.Length;

        if (argumentCount > 1)
        {
            return CommandModel.Failed(Diagnostics.CommandMustBeParameterless, location, method.Name);
        }

        var isAsync = ReturnKindOf(method.ReturnType) is ReturnKind.Task or ReturnKind.TaskOfResult or ReturnKind.ValueTask or ReturnKind.ValueTaskOfResult;

        if (!isAsync && !method.ReturnsVoid)
        {
            return CommandModel.Failed(Diagnostics.CommandReturnType, location, method.Name, method.ReturnType.ToDisplayString());
        }

        var returnKind = ReturnKindOf(method.ReturnType);
        var attribute = context.Attributes[0];
        var canExecute = NamedString(attribute, "CanExecute");
        var canExecuteIsMethod = false;

        if (canExecute != null && !ValidateCanExecute(containingType, canExecute, argumentCount, parameters, out canExecuteIsMethod, out var error))
        {
            return CommandModel.Failed(Diagnostics.CanExecuteMember, location, canExecute);
        }

        return new CommandModel(
            Namespace: containingType.ContainingNamespace.IsGlobalNamespace
                ? null
                : containingType.ContainingNamespace.ToDisplayString(),
            Headers: TypeWriter.Headers(containingType),
            TypeName: TypeWriter.DisplayName(containingType),
            MethodName: method.Name,
            CommandName: TypeWriter.CommandNameFor(method.Name),
            ParameterType: argumentCount == 1 ? parameters[0].Type.ToDisplayString(TypeFormat) : null,
            GuardsParameter: argumentCount == 1 && GuardsParameter(parameters[0].Type),
            IsAsync: isAsync,
            ReturnsValue: returnKind is ReturnKind.TaskOfResult or ReturnKind.ValueTaskOfResult,
            IsValueTask: returnKind is ReturnKind.ValueTask or ReturnKind.ValueTaskOfResult,
            HasCancellationToken: hasCancellationToken,
            CanExecute: canExecute,
            CanExecuteIsMethod: canExecuteIsMethod,
            AllowConcurrentExecutions: NamedBool(attribute, "AllowConcurrentExecutions"),
            FlowExceptionsToTaskScheduler: NamedBool(attribute, "FlowExceptionsToTaskScheduler"),
            IncludeCancelCommand: NamedBool(attribute, "IncludeCancelCommand"),
            Location: location,
            Error: null,
            ErrorArguments: ImmutableArray<string>.Empty);
    }

    private static bool ValidateCanExecute(
      INamedTypeSymbol type,
      string name,
      int argumentCount,
      ImmutableArray<IParameterSymbol> parameters,
      out bool isMethod,
      out string? error)
    {
        isMethod = false;
        error = null;

        var member = FindMember(type, name);

        if (argumentCount == 0)
        {
            var isBoolMethod = member is IMethodSymbol method && method.Parameters.Length == 0 && method.ReturnType.SpecialType == SpecialType.System_Boolean;
            var isBoolValue = member is IPropertySymbol property && property.Type.SpecialType == SpecialType.System_Boolean
              || member is IFieldSymbol field && field.Type.SpecialType == SpecialType.System_Boolean;

            isMethod = isBoolMethod;

            return isBoolMethod || isBoolValue;
        }

        var takesParameter = member is IMethodSymbol predicate
          && predicate.ReturnType.SpecialType == SpecialType.System_Boolean
          && predicate.Parameters.Length == 1
          && SymbolEqualityComparer.Default.Equals(predicate.Parameters[0].Type, parameters[0].Type);

        isMethod = takesParameter;

        return takesParameter;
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

    private static bool IsCancellationToken(ITypeSymbol type) => type.ToDisplayString() == "System.Threading.CancellationToken";

    /// <summary>
    /// A non-nullable reference parameter reaches the generated lambda as <c>T?</c>, and passing it on
    /// where the method declares <c>T</c> is CS8604, which breaks a consumer with
    /// <c>TreatWarningsAsErrors</c>. Such a parameter gets a null check; a value type or an explicitly
    /// nullable parameter needs none.
    /// </summary>
    private static bool GuardsParameter(ITypeSymbol type)
    {
        return type.IsReferenceType && type.NullableAnnotation != NullableAnnotation.Annotated;
    }

    private static ReturnKind ReturnKindOf(ITypeSymbol type)
    {
        var definition = type.OriginalDefinition.ToDisplayString();

        return definition switch
        {
            "System.Threading.Tasks.Task" => ReturnKind.Task,
            "System.Threading.Tasks.Task<TResult>" => ReturnKind.TaskOfResult,
            "System.Threading.Tasks.ValueTask" => ReturnKind.ValueTask,
            "System.Threading.Tasks.ValueTask<TResult>" => ReturnKind.ValueTaskOfResult,
            _ => ReturnKind.Void,
        };
    }

    private static string? NamedString(AttributeData attribute, string name)
    {
        return attribute.NamedArguments
          .Where(argument => argument.Key == name)
          .Select(argument => argument.Value.Value as string)
          .FirstOrDefault(value => value != null);
    }

    private static bool NamedBool(AttributeData attribute, string name)
    {
        return attribute.NamedArguments
          .Where(argument => argument.Key == name)
          .Select(argument => argument.Value.Value as bool? ?? false)
          .FirstOrDefault(value => value);
    }

    private static void Emit(SourceProductionContext context, ImmutableArray<CommandModel> models)
    {
        foreach (var model in models)
        {
            if (model.Error != null)
            {
                context.ReportDiagnostic(Diagnostic.Create(model.Error, model.Location, model.ErrorArguments.ToArray()));
                continue;
            }

            var source = new StringBuilder();
            source.AppendLine("// <auto-generated/>");
            source.AppendLine("#nullable enable");
            source.AppendLine();
            WriteTypeOpening(source, model.Namespace, model.Headers);

            var commandType = model.IsAsync
              ? model.ParameterType == null ? AsyncRelayCommandType : AsyncRelayCommandType + "<" + model.ParameterType + ">"
              : model.ParameterType == null ? RelayCommandType : RelayCommandType + "<" + model.ParameterType + ">";

            var fieldName = "_" + char.ToLowerInvariant(model.CommandName[0]) + model.CommandName.Substring(1);

            source.Append("    private ").Append(commandType).Append("? ").Append(fieldName).AppendLine(";");
            source.AppendLine();
            source.Append("    public ").Append(commandType).Append(' ').Append(model.CommandName).Append(" => ")
              .Append(fieldName).Append(" ??= new ").Append(commandType).Append('(')
              .Append(Arguments(model)).Append(')').Append(Initializer(model)).AppendLine(";");

            if (model.IncludeCancelCommand)
            {
                var cancelField = "_" + char.ToLowerInvariant(model.CommandName[0]) + model.CommandName.Substring(1) + "Cancel";
                var cancelName = model.CommandName.Substring(0, model.CommandName.Length - "Command".Length) + "CancelCommand";

                source.AppendLine();
                source.Append("    private ").Append(RelayCommandType).Append("? ").Append(cancelField).AppendLine(";");
                source.AppendLine();
                source.Append("    public ").Append(RelayCommandType).Append(' ').Append(cancelName).Append(" => ")
                  .Append(cancelField).Append(" ??= new ").Append(RelayCommandType).Append('(')
                  .Append(model.CommandName).Append(".Cancel, () => ").Append(model.CommandName).AppendLine(".CanBeCanceled);");
            }

            WriteTypeClosing(source, model.Headers.Length);

            var hintName = model.TypeName.Replace('<', '_').Replace('>', '_') + "." + model.CommandName + ".g.cs";
            context.AddSource(hintName, SourceText.From(source.ToString(), Encoding.UTF8));
        }
    }

    private static string Arguments(CommandModel model)
    {
        return CanExecuteArgument(model, ExecuteArgument(model));
    }

    private static string ExecuteArgument(CommandModel model)
    {
        if (model.ParameterType == null)
        {
            if (!model.IsAsync)
            {
                return model.MethodName;
            }

            return model.HasCancellationToken
              ? "cancellationToken => " + AsTask(model, model.MethodName + "(cancellationToken)")
              : "() => " + AsTask(model, model.MethodName + "()");
        }

        if (!model.IsAsync)
        {
            // Значимый тип и явно nullable-параметр предупреждения не дают, поэтому проверка нужна только
            // для non-nullable ссылки: иначе лямбда передаёт string? туда, где объявлен string (CS8604).
            return model.GuardsParameter
              ? "parameter => { if (parameter is null) { return; } " + model.MethodName + "(parameter); }"
              : "parameter => " + model.MethodName + "(parameter)";
        }

        var call = model.HasCancellationToken
          ? model.MethodName + "(parameter, cancellationToken)"
          : model.MethodName + "(parameter)";

        var lambda = model.HasCancellationToken
          ? "(parameter, cancellationToken) => "
          : "parameter => ";

        return model.GuardsParameter
          ? lambda + "{ if (parameter is null) { return global::System.Threading.Tasks.Task.CompletedTask; } return " + AsTask(model, call) + "; }"
          : lambda + AsTask(model, call);
    }

    private static string AsTask(CommandModel model, string call)
    {
        return model.IsValueTask ? call + ".AsTask()" : call;
    }

    private static string CanExecuteArgument(CommandModel model, string execute)
    {
        if (model.CanExecute == null)
        {
            return execute;
        }

        if (model.ParameterType == null)
        {
            return execute + ", " + (model.CanExecuteIsMethod ? model.CanExecute : "() => " + model.CanExecute);
        }

        return execute + ", " + (model.GuardsParameter
          ? "parameter => parameter is not null && " + model.CanExecute + "(parameter)"
          : "parameter => " + model.CanExecute + "(parameter!)");
    }

    private static string Initializer(CommandModel model)
    {
        var settings = new List<string>();

        if (model.IsAsync && model.AllowConcurrentExecutions)
        {
            settings.Add("AllowConcurrentExecutions = true");
        }

        if (model.IsAsync && model.FlowExceptionsToTaskScheduler)
        {
            settings.Add("FlowExceptionsToTaskScheduler = true");
        }

        return settings.Count == 0 ? string.Empty : " { " + string.Join(", ", settings) + " }";
    }

    private static void WriteTypeOpening(StringBuilder source, string? @namespace, ImmutableArray<string> headers)
    {
        if (@namespace != null)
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

    private enum ReturnKind
    {
        Void,
        Task,
        TaskOfResult,
        ValueTask,
        ValueTaskOfResult,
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
        string? ParameterType,
        bool IsAsync,
        bool ReturnsValue,
        bool IsValueTask,
        bool HasCancellationToken,
        string? CanExecute,
        bool CanExecuteIsMethod,
        bool GuardsParameter,
        bool AllowConcurrentExecutions,
        bool FlowExceptionsToTaskScheduler,
        bool IncludeCancelCommand,
        Location? Location,
        DiagnosticDescriptor? Error,
        ImmutableArray<string> ErrorArguments)
    {
        public static CommandModel Failed(DiagnosticDescriptor error, Location? location, params string[] arguments)
        {
            return new CommandModel(
                null,
                ImmutableArray<string>.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                null,
                false,
                false,
                false,
                false,
                null,
                false,
                false,
                false,
                false,
                false,
                location,
                error,
                arguments.ToImmutableArray());
        }
    }
}
