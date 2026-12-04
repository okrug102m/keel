using System.Collections.Immutable;
using System.Text;
using Keel.Generators.Infrastructure;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Keel.Generators.Messaging;

/// <summary>
/// Turns <c>[MessageHandler]</c> methods into one <c>IMessageHandlerHost</c> implementation per type:
/// the framework subscribes the methods when the screen, fragment, dialog or window is created and disposes
/// the subscriptions when it is destroyed, so the application does not keep a bag of subscriptions by hand.
/// </summary>
[Generator(LanguageNames.CSharp)]
public sealed class MessageHandlerGenerator : IIncrementalGenerator
{
    private const string AttributeMetadataName = "Keel.Attributes.MessageHandlerAttribute";
    private const string ScreenType = "global::Keel.Abstractions.Services.IMessengerService";
    private const string ApplicationType = "global::Keel.Abstractions.Services.IApplicationMessenger";
    private const string CancellationTokenType = "System.Threading.CancellationToken";

    private static readonly SymbolDisplayFormat TypeFormat = SymbolDisplayFormat.FullyQualifiedFormat
        .AddMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var members = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                AttributeMetadataName,
                static (node, _) => node is MethodDeclarationSyntax,
                static (syntaxContext, _) => CreateModel(syntaxContext))
            .Where(static model => model is not null)
            .Collect();

        context.RegisterSourceOutput(members, static (productionContext, items) => Emit(productionContext, items!));
    }

    private static HandlerMember? CreateModel(GeneratorAttributeSyntaxContext context)
    {
        if (context.TargetSymbol is not IMethodSymbol method || context.TargetNode is not MethodDeclarationSyntax syntax)
        {
            return null;
        }

        var type = method.ContainingType;
        var key = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
        var location = syntax.Identifier.GetLocation();

        if (!TypeWriter.IsPartial(type))
        {
            return HandlerMember.Failed(key, Diagnostics.HandlerTypeMustBePartial, location, TypeWriter.DisplayName(type));
        }

        if (!TypeWriter.ValidateOwner(type, out var ownerError, out var ownerArguments))
        {
            return HandlerMember.Failed(key, ownerError!, location, ownerArguments);
        }

        var parameters = method.Parameters;
        var hasCancellationToken = parameters.Length > 0 && IsCancellationToken(parameters[parameters.Length - 1].Type);
        var messageCount = hasCancellationToken ? parameters.Length - 1 : parameters.Length;

        if (messageCount != 1
          || method.IsGenericMethod
          || (!method.ReturnsVoid && !IsTask(method.ReturnType)))
        {
            return HandlerMember.Failed(key, Diagnostics.HandlerSignature, location, method.Name);
        }

        var attribute = context.Attributes[0];
        var weak = NamedBool(attribute, "Weak");
        var dispatchToUi = NamedBool(attribute, "DispatchToUi") ?? false;
        var scope = NamedEnum(attribute, "Scope");
        var isAsync = IsTask(method.ReturnType);

        if (isAsync && weak == true)
        {
            return HandlerMember.Failed(key, Diagnostics.AsyncHandlerCannotBeWeak, location, method.Name);
        }

        return new HandlerMember(
            TypeKey: key,
            Namespace: type.ContainingNamespace.IsGlobalNamespace ? null : type.ContainingNamespace.ToDisplayString(),
            Headers: TypeWriter.AddInterface(
              type,
              "global::Keel.Abstractions.Hosts.IMessageHandlerHost",
              TypeWriter.Headers(type)),
            TypeName: TypeWriter.DisplayName(type),
            MethodName: method.Name,
            MessageType: parameters[0].Type.ToDisplayString(TypeFormat),
            IsAsync: isAsync,
            HasCancellationToken: hasCancellationToken,
            Weak: !isAsync && weak != false,
            DispatchToUi: dispatchToUi,
            Application: scope == "Application",
            Location: location,
            Error: null,
            ErrorArguments: ImmutableArray<string>.Empty);
    }

    private static bool IsCancellationToken(ITypeSymbol type) => type.ToDisplayString() == CancellationTokenType;

    private static bool IsTask(ITypeSymbol type) => type.ToDisplayString() == "System.Threading.Tasks.Task";

    private static bool? NamedBool(AttributeData attribute, string name)
    {
        foreach (var argument in attribute.NamedArguments)
        {
            if (argument.Key == name && argument.Value.Value is bool value)
            {
                return value;
            }
        }

        return null;
    }

    private static string? NamedEnum(AttributeData attribute, string name)
    {
        foreach (var argument in attribute.NamedArguments)
        {
            if (argument.Key == name && argument.Value.Type is INamedTypeSymbol enumType)
            {
                foreach (var field in enumType.GetMembers().OfType<IFieldSymbol>())
                {
                    if (field.HasConstantValue && Equals(field.ConstantValue, argument.Value.Value))
                    {
                        return field.Name;
                    }
                }
            }
        }

        return null;
    }

    private static void Emit(SourceProductionContext context, ImmutableArray<HandlerMember?> members)
    {
        foreach (var group in members
          .Where(model => model is not null)
          .Select(model => model!)
          .GroupBy(model => model.TypeKey, StringComparer.Ordinal)
          .OrderBy(group => group.Key, StringComparer.Ordinal))
        {
            List<HandlerMember> handlers = [];

            foreach (var member in group)
            {
                if (member.Error is not null)
                {
                    context.ReportDiagnostic(Diagnostic.Create(member.Error, member.Location, member.ErrorArguments.ToArray()));
                    continue;
                }

                handlers.Add(member);
            }

            if (handlers.Count > 0)
            {
                Write(context, handlers);
            }
        }
    }

    private static void Write(SourceProductionContext context, List<HandlerMember> handlers)
    {
        var type = handlers[0];
        var source = new StringBuilder();

        source.AppendLine("// <auto-generated/>");
        source.AppendLine("#nullable enable");
        source.AppendLine();
        WriteTypeOpening(source, type.Namespace, type.Headers);
        source.AppendLine("    public global::System.IDisposable AttachMessages(");
        source.Append("      ").Append(ScreenType).AppendLine("? screen,");
        source.Append("      ").Append(ApplicationType).AppendLine("? application)");
        source.AppendLine("    {");
        source.AppendLine("        var bag = new global::Keel.Models.Common.DisposableBag();");
        source.AppendLine();
        WriteGroup(source, handlers, application: false, "screen");
        WriteGroup(source, handlers, application: true, "application");
        source.AppendLine("        return bag;");
        source.AppendLine("    }");
        WriteTypeClosing(source, type.Headers.Count);

        var hintName = type.TypeName.Replace('<', '_').Replace('>', '_') + ".MessageHandlers.g.cs";
        context.AddSource(hintName, SourceText.From(source.ToString(), Encoding.UTF8));
    }

    private static void WriteGroup(StringBuilder source, List<HandlerMember> handlers, bool application, string channel)
    {
        var group = handlers.Where(handler => handler.Application == application).ToArray();

        if (group.Length == 0)
        {
            return;
        }

        source.Append("        if (").Append(channel).AppendLine(" != null)");
        source.AppendLine("        {");

        foreach (var handler in group)
        {
            source.Append("            bag.Add(").Append(channel).Append(".Subscribe<").Append(handler.MessageType).Append(">(");

            if (handler.IsAsync)
            {
                source.Append(handler.HasCancellationToken
                  ? "(message, token) => " + handler.MethodName + "(message, token)"
                  : "(message, _) => " + handler.MethodName + "(message)");

                source.Append(", new global::Keel.Models.Messaging.MessageSubscription { Weak = false");

                if (handler.DispatchToUi)
                {
                    source.Append(", DispatchToUi = true");
                }

                source.Append(" }");
            }
            else if (handler.DispatchToUi)
            {
                source.Append(handler.MethodName)
                  .Append(", new global::Keel.Models.Messaging.MessageSubscription { DispatchToUi = true }");
            }
            else if (handler.Weak)
            {
                source.Append(handler.MethodName);
            }
            else
            {
                source.Append(handler.MethodName).Append(", new global::Keel.Models.Messaging.MessageSubscription { Weak = false }");
            }

            source.AppendLine("));");
        }

        source.AppendLine("        }");
        source.AppendLine();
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
    /// One <c>[MessageHandler]</c> method, or a diagnostic when the declaration cannot work.
    /// </summary>
    internal sealed record HandlerMember(
        string TypeKey,
        string? Namespace,
        EquatableArray<string> Headers,
        string TypeName,
        string MethodName,
        string MessageType,
        bool IsAsync,
        bool HasCancellationToken,
        bool Weak,
        bool DispatchToUi,
        bool Application,
        LocationRef Location,
        DiagnosticDescriptor? Error,
        EquatableArray<string> ErrorArguments)
    {
        public static HandlerMember Failed(
          string typeKey,
          DiagnosticDescriptor error,
          Location? location,
          params string[] arguments)
        {
            return new HandlerMember(
                typeKey,
                null,
                ImmutableArray<string>.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                false,
                false,
                true,
                false,
                false,
                location,
                error,
                arguments.ToImmutableArray());
        }
    }
}
