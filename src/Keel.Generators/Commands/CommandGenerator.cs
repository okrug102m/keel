using System.Collections.Immutable;
using System.Text;
using Keel.Generators.Infrastructure;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Keel.Generators.Commands;

/// <summary>
/// Turns <c>[Command]</c> methods into command properties: a method that returns nothing becomes a
/// <c>RelayCommand</c> (or <c>RelayCommand&lt;T&gt;</c> when it takes a parameter), a method that returns a
/// task becomes an <c>AsyncRelayCommand</c> of the same shape.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class CommandGenerator : IIncrementalGenerator
{
    private const string AttributeMetadataName = "Keel.Attributes.CommandAttribute";
    private const string PublishesMetadataName = "Keel.Attributes.PublishesAttribute";
    private const string ManagedObjectMetadataName = "Keel.Models.Common.ManagedObject";
    private const string BindableBaseMetadataName = "Keel.Models.Common.BindableBase";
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

        if (!TypeWriter.ValidateOwner(containingType, out var ownerError, out var ownerArguments))
        {
            return CommandModel.Failed(ownerError!, location, ownerArguments);
        }

        var parameters = method.Parameters;
        var hasCancellationToken = parameters.Length > 0 && IsCancellationToken(parameters[parameters.Length - 1].Type);
        var argumentCount = hasCancellationToken ? parameters.Length - 1 : parameters.Length;

        if (argumentCount > 1)
        {
            return CommandModel.Failed(Diagnostics.CommandMustBeParameterless, location, method.Name);
        }

        var returnKind = ReturnKindOf(method.ReturnType);
        var isAsync = returnKind is ReturnKind.Task or ReturnKind.TaskOfResult or ReturnKind.ValueTask or ReturnKind.ValueTaskOfResult;

        if (!isAsync && !method.ReturnsVoid)
        {
            return CommandModel.Failed(Diagnostics.CommandReturnType, location, method.Name, method.ReturnType.ToDisplayString());
        }

        var commandName = TypeWriter.CommandNameFor(method.Name);

        if (FindMember(containingType, commandName) is not null)
        {
            return CommandModel.Failed(Diagnostics.CommandNameTaken, location, commandName, method.Name);
        }

        var attribute = context.Attributes[0];
        var allowConcurrent = NamedBool(attribute, "AllowConcurrent");
        var rethrowOnTask = NamedBool(attribute, "RethrowOnTask");
        var withCancelCommand = NamedBool(attribute, "WithCancelCommand");

        if (!isAsync && allowConcurrent)
        {
            return CommandModel.Failed(Diagnostics.CommandOptionNeedsAsync, location, "AllowConcurrent", method.Name);
        }

        if (!isAsync && rethrowOnTask)
        {
            return CommandModel.Failed(Diagnostics.CommandOptionNeedsAsync, location, "RethrowOnTask", method.Name);
        }

        if (!isAsync && withCancelCommand)
        {
            return CommandModel.Failed(Diagnostics.CommandOptionNeedsAsync, location, "WithCancelCommand", method.Name);
        }

        var canExecute = NamedString(attribute, "CanExecute");
        var canExecuteIsMethod = false;
        var requiresValid = NamedBool(attribute, "RequiresValid");

        if (requiresValid && !ImplementsNotifyDataErrorInfo(containingType))
        {
            return CommandModel.Failed(
              Diagnostics.RequiresValidNeedsValidation,
              location,
              method.Name,
              TypeWriter.DisplayName(containingType));
        }

        var publishesType = PublishesTypeOf(method);

        if (publishesType is not null && !DerivesFromManagedObject(containingType))
        {
            return CommandModel.Failed(
              Diagnostics.PublishesNeedsManagedObject,
              location,
              method.Name,
              TypeWriter.DisplayName(containingType));
        }

        if (canExecute is not null && !ValidateCanExecute(containingType, canExecute, argumentCount, parameters, out canExecuteIsMethod, out var error))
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
            CommandName: commandName,
            ParameterType: argumentCount == 1 ? parameters[0].Type.ToDisplayString(TypeFormat) : null,
            GuardsParameter: argumentCount == 1 && GuardsParameter(parameters[0].Type),
            IsAsync: isAsync,
            ReturnsValue: returnKind is ReturnKind.TaskOfResult or ReturnKind.ValueTaskOfResult,
            IsValueTask: returnKind is ReturnKind.ValueTask or ReturnKind.ValueTaskOfResult,
            HasCancellationToken: hasCancellationToken,
            CanExecute: canExecute,
            CanExecuteIsMethod: canExecuteIsMethod,
            RequiresValid: requiresValid,
            ActivatesSources: DerivesFromBindableBase(containingType),
            PublishesType: publishesType,
            AllowConcurrent: allowConcurrent,
            RethrowOnTask: rethrowOnTask,
            WithCancelCommand: withCancelCommand,
            Location: location,
            Error: null,
            ErrorArguments: ImmutableArray<string>.Empty);
    }

    private static bool ImplementsNotifyDataErrorInfo(INamedTypeSymbol type)
    {
        return type.AllInterfaces.Any(candidate => candidate.ToDisplayString() == "System.ComponentModel.INotifyDataErrorInfo");
    }

    /// <summary>
    /// Type of the message a <c>[Publishes]</c> command sends, or <c>null</c> when the attribute is absent.
    /// </summary>
    private static string? PublishesTypeOf(IMethodSymbol method)
    {
        foreach (var attribute in method.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() != PublishesMetadataName
              || attribute.ConstructorArguments.Length != 1)
            {
                continue;
            }

            return attribute.ConstructorArguments[0].Value is INamedTypeSymbol messageType
              ? messageType.ToDisplayString(TypeFormat)
              : null;
        }

        return null;
    }

    /// <summary>
    /// Whether the type can call <c>EnsureDependentSources</c>, that is, whether the command property has to
    /// activate the <c>[DependsOn]</c> subscriptions it may carry.
    /// </summary>
    private static bool DerivesFromBindableBase(INamedTypeSymbol type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.ToDisplayString() == BindableBaseMetadataName)
            {
                return true;
            }
        }

        return false;
    }

    private static bool DerivesFromManagedObject(INamedTypeSymbol type)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (current.ToDisplayString() == ManagedObjectMetadataName)
            {
                return true;
            }
        }

        return false;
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
        for (var current = type; current is not null; current = current.BaseType)
        {
            var member = current.GetMembers(name).FirstOrDefault(candidate => TypeWriter.CanBeReferencedFrom(candidate, type));
            if (member is not null)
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
          .FirstOrDefault(value => value is not null);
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
        var emittedHints = new HashSet<string>(StringComparer.Ordinal);
        var duplicates = models
          .Where(model => model.Error is null)
          .GroupBy(model => (model.TypeName, model.CommandName))
          .Where(group => group.Count() > 1)
          .ToArray();
        var duplicateKeys = new HashSet<(string TypeName, string CommandName)>(
          duplicates.Select(group => group.Key));

        foreach (var group in duplicates)
        {
            var first = group.First();
            context.ReportDiagnostic(Diagnostic.Create(
              Diagnostics.CommandNameTaken,
              first.Location,
              first.CommandName,
              string.Join(", ", group.Select(model => model.MethodName))));
        }

        foreach (var model in models)
        {
            if (model.Error is not null)
            {
                context.ReportDiagnostic(Diagnostic.Create(model.Error, model.Location, model.ErrorArguments.ToArray()));
                continue;
            }

            if (duplicateKeys.Contains((model.TypeName, model.CommandName)))
            {
                continue;
            }

            var source = new StringBuilder();
            source.AppendLine("// <auto-generated/>");
            source.AppendLine("#nullable enable");
            source.AppendLine();
            WriteTypeOpening(source, model.Namespace, model.Headers);

            var commandType = model.IsAsync
              ? model.ParameterType is null ? AsyncRelayCommandType : AsyncRelayCommandType + "<" + model.ParameterType + ">"
              : model.ParameterType is null ? RelayCommandType : RelayCommandType + "<" + model.ParameterType + ">";

            var fieldName = "_" + char.ToLowerInvariant(model.CommandName[0]) + model.CommandName.Substring(1);

            source.Append("    private ").Append(commandType).Append("? ").Append(fieldName).AppendLine(";");
            source.AppendLine();

            if (model.RequiresValid)
            {
                // The command watches validity: without a subscription CanExecute would stay stale until the next
                // UI pass, and the button would look enabled while the model has an error.
                var createName = "Create" + model.CommandName;

                WriteCommandProperty(source, model, commandType, fieldName, createName);
                source.AppendLine();
                source.Append("    private ").Append(commandType).Append(' ').Append(createName).AppendLine("()");
                source.AppendLine("    {");
                source.Append("        var command = new ").Append(commandType).Append('(')
                  .Append(Arguments(model)).Append(')').Append(Initializer(model)).AppendLine(";");
                source.AppendLine("        ErrorsChanged += (_, _) => command.NotifyCanExecuteChanged();");
                source.AppendLine("        return command;");
                source.AppendLine("    }");
            }
            else
            {
                WriteCommandProperty(source, model, commandType, fieldName, factoryName: null);
            }

            if (model.WithCancelCommand)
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

            WritePublish(source, model);

            WriteTypeClosing(source, model.Headers.Count);

            // The file name comes from the method, not the command: Save and SaveAsync give the same command name,
            // and a duplicate hint name would crash the generator instead of giving a clear compiler error.
            var hintBase = model.TypeName.Replace('<', '_').Replace('>', '_')
              + "." + model.MethodName.TrimStart('@');
            var hintName = hintBase + ".g.cs";

            for (var suffix = 2; !emittedHints.Add(hintName); suffix++)
            {
                hintName = hintBase + "." + suffix + ".g.cs";
            }

            context.AddSource(hintName, SourceText.From(source.ToString(), Encoding.UTF8));
        }
    }

    /// <summary>
    /// Emits the lazy property that creates the command on first access. When the type derives from
    /// <c>BindableBase</c>, the getter also activates the <c>[DependsOn]</c> subscriptions, so a view that
    /// binds only the command still follows its sources. A non-empty factory name builds the command through
    /// that method instead of inline.
    /// </summary>
    private static void WriteCommandProperty(
      StringBuilder source,
      CommandModel model,
      string commandType,
      string fieldName,
      string? factoryName)
    {
        var create = factoryName is null
          ? "new " + commandType + "(" + Arguments(model) + ")" + Initializer(model)
          : factoryName + "()";

        if (!model.ActivatesSources)
        {
            source.Append("    public ").Append(commandType).Append(' ').Append(model.CommandName).Append(" => ")
              .Append(fieldName).Append(" ??= ").Append(create).AppendLine(";");
            return;
        }

        // The command is often the only member the view reads: when only it is bound, no PropertyChanged
        // subscription happens and the [DependsOn] sources would stay unhooked; CanExecute would not change
        // until the screen is recreated.
        source.Append("    public ").Append(commandType).Append(' ').Append(model.CommandName).AppendLine();
        source.AppendLine("    {");
        source.AppendLine("        get");
        source.AppendLine("        {");
        source.AppendLine("            EnsureDependentSources();");
        source.Append("            return ").Append(fieldName).Append(" ??= ").Append(create).AppendLine(";");
        source.AppendLine("        }");
        source.AppendLine("    }");
    }

    /// <summary>
    /// Emits the helper that sends the <c>[Publishes]</c> message through the channel of the scope the object
    /// was created from.
    /// </summary>
    private static void WritePublish(StringBuilder source, CommandModel model)
    {
        if (model.PublishesType is null)
        {
            return;
        }

        source.AppendLine();
        source.Append("    private void Publish").Append(model.CommandName).AppendLine("()");
        source.AppendLine("    {");
        source.AppendLine("        if (Messenger is global::Keel.Abstractions.Services.IMessengerService messages)");
        source.AppendLine("        {");
        // PublishAsync, not Publish: the message type may have an asynchronous handler, and a synchronous
        // publish of that channel throws instead of blocking the calling thread.
        source.Append("            global::Keel.Tasks.TaskExtensions.FireAndForget(messages.PublishAsync(new ")
          .Append(model.PublishesType)
          .AppendLine("()));");
        source.AppendLine("        }");
        source.AppendLine("    }");
    }

    private static string Arguments(CommandModel model)
    {
        var execute = model.PublishesType is null ? ExecuteArgument(model) : ExecuteWithPublish(model);

        return CanExecuteArgument(model, execute);
    }

    /// <summary>
    /// Body of the command that publishes a message after the method finishes: an exception skips the
    /// publish, so a subscriber never hears about a failure that did not happen.
    /// </summary>
    private static string ExecuteWithPublish(CommandModel model)
    {
        var publish = "Publish" + model.CommandName + "();";

        if (!model.IsAsync)
        {
            if (model.ParameterType is null)
            {
                return "() => { " + model.MethodName + "(); " + publish + " }";
            }

            var guard = model.GuardsParameter ? "if (parameter is null) { return; } " : string.Empty;

            return "parameter => { " + guard + model.MethodName + "(parameter); " + publish + " }";
        }

        if (model.ParameterType is null)
        {
            var parameter = model.HasCancellationToken ? "cancellationToken" : "()";
            var argument = model.HasCancellationToken ? "cancellationToken" : string.Empty;
            var awaitCall = Await(model, model.MethodName + "(" + argument + ")");

            return "async " + parameter + " => { " + awaitCall + " " + publish + " }";
        }

        var parameterGuard = model.GuardsParameter ? "if (parameter is null) { return; } " : string.Empty;
        var lambda = model.HasCancellationToken ? "(parameter, cancellationToken)" : "parameter";
        var call = model.HasCancellationToken ? "parameter, cancellationToken" : "parameter";

        return "async " + lambda + " => { " + parameterGuard + Await(model, model.MethodName + "(" + call + ")") + " " + publish + " }";
    }

    private static string ExecuteArgument(CommandModel model)
    {
        if (model.ParameterType is null)
        {
            if (!model.IsAsync)
            {
                return model.MethodName;
            }

            if (model.ReturnsValue)
            {
                return model.HasCancellationToken
                  ? "async cancellationToken => { " + Await(model, model.MethodName + "(cancellationToken)") + " }"
                  : "async () => { " + Await(model, model.MethodName + "()") + " }";
            }

            return model.HasCancellationToken
              ? "cancellationToken => " + AsTask(model, model.MethodName + "(cancellationToken)")
              : "() => " + AsTask(model, model.MethodName + "()");
        }

        if (!model.IsAsync)
        {
            // A value type and an explicitly nullable parameter raise no warning, so the check is needed only
            // for a non-nullable reference: otherwise the lambda passes string? where string is declared (CS8604).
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

        if (model.ReturnsValue)
        {
            var awaitCall = Await(model, call);

            return model.GuardsParameter
              ? "async " + lambda + "{ if (parameter is null) { return; } " + awaitCall + " }"
              : "async " + lambda + "{ " + awaitCall + " }";
        }

        return model.GuardsParameter
          ? lambda + "{ if (parameter is null) { return global::System.Threading.Tasks.Task.CompletedTask; } return " + AsTask(model, call) + "; }"
          : lambda + AsTask(model, call);
    }

    private static string Await(CommandModel model, string call)
    {
        return model.ReturnsValue ? "_ = await " + AsTask(model, call) + ";" : "await " + AsTask(model, call) + ";";
    }

    private static string AsTask(CommandModel model, string call)
    {
        return model.IsValueTask ? call + ".AsTask()" : call;
    }

    private static string CanExecuteArgument(CommandModel model, string execute)
    {
        if (model.ParameterType is null)
        {
            var predicate = ParameterlessCanExecute(model);

            return predicate is null ? execute : execute + ", " + predicate;
        }

        var body = ParameterizedCanExecute(model);

        return body is null ? execute : execute + ", parameter => " + body;
    }

    private static string? ParameterlessCanExecute(CommandModel model)
    {
        if (!model.RequiresValid && model.CanExecute is null)
        {
            return null;
        }

        var own = model.CanExecute is null
          ? null
          : model.CanExecuteIsMethod ? model.CanExecute + "()" : model.CanExecute;

        if (!model.RequiresValid)
        {
            return model.CanExecuteIsMethod ? model.CanExecute : "() => " + model.CanExecute;
        }

        return own is null ? "() => !HasErrors" : "() => !HasErrors && " + own;
    }

    private static string? ParameterizedCanExecute(CommandModel model)
    {
        string? body = model.RequiresValid ? "!HasErrors" : null;

        if (model.CanExecute is not null)
        {
            var own = model.GuardsParameter
              ? "parameter is not null && " + model.CanExecute + "(parameter)"
              : model.CanExecute + "(parameter!)";

            body = body is null ? own : body + " && " + own;
        }

        return body;
    }

    private static string Initializer(CommandModel model)
    {
        List<string> settings = [];

        if (model.IsAsync && model.AllowConcurrent)
        {
            settings.Add("AllowConcurrent = true");
        }

        if (model.IsAsync && model.RethrowOnTask)
        {
            settings.Add("RethrowOnTask = true");
        }

        return settings.Count == 0 ? string.Empty : " { " + string.Join(", ", settings) + " }";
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
        EquatableArray<string> Headers,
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
        bool RequiresValid,
        bool ActivatesSources,
        string? PublishesType,
        bool GuardsParameter,
        bool AllowConcurrent,
        bool RethrowOnTask,
        bool WithCancelCommand,
        LocationRef Location,
        DiagnosticDescriptor? Error,
        EquatableArray<string> ErrorArguments)
    {
        public static CommandModel Failed(DiagnosticDescriptor error, Location? location, params string[] arguments)
        {
            return new CommandModel(
                Namespace: null,
                Headers: ImmutableArray<string>.Empty,
                TypeName: string.Empty,
                MethodName: string.Empty,
                CommandName: string.Empty,
                ParameterType: null,
                IsAsync: false,
                ReturnsValue: false,
                IsValueTask: false,
                HasCancellationToken: false,
                CanExecute: null,
                CanExecuteIsMethod: false,
                RequiresValid: false,
                ActivatesSources: false,
                PublishesType: null,
                GuardsParameter: false,
                AllowConcurrent: false,
                RethrowOnTask: false,
                WithCancelCommand: false,
                Location: location,
                Error: error,
                ErrorArguments: arguments.ToImmutableArray());
        }
    }
}
