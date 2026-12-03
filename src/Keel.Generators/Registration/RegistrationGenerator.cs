using System.Collections.Immutable;
using System.Text;
using Keel.Generators.Infrastructure;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Keel.Generators.Registration;

/// <summary>
/// Writes the registration of the view models and fragments of the assembly being compiled, so the
/// composition root does not have to find them by reflection.
/// </summary>
/// <remarks>
/// The generated type implements <c>Keel.Abstractions.Runtime.IKeelRegistration</c> and is named in the base class of
/// the application, which makes trimming and NativeAOT see every screen. Assemblies the compiler cannot see —
/// plugins loaded at run time — still go through <c>AddKeel(assemblies)</c>.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class RegistrationGenerator : IIncrementalGenerator
{
    private const string Namespace = "Keel.Generated";
    private const string ClassName = "KeelRegistration";
    private const string InterfaceName = "Keel.Abstractions.Runtime.IKeelRegistration";
    private const string ViewModelName = "Keel.Abstractions.Models.IViewModel";
    private const string FragmentName = "Keel.Abstractions.Models.IFragment";
    private const string WindowViewModelName = "Keel.Abstractions.Models.IWindowViewModel";
    private const string HelpersName = "Keel.Services.Composition.RegistrationHelpers";
    private const string RouteAttributeName = "Keel.Attributes.RouteAttribute";
    private const string RouteTableInterfaceName = "Keel.Abstractions.Models.IRouteTable";
    private const string RouteTableClassName = "KeelRoutes";
    private const string DialogAttributeName = "Keel.Attributes.DialogAttribute";
    private const string ViewAttributeName = "Keel.Attributes.ViewAttribute";
    private const string DialogTableInterfaceName = "Keel.Abstractions.Views.IDialogTable";
    private const string DialogTableClassName = "KeelDialogs";
    private const string DialogSourceName = "IDialogResultSource`1";
    private const string ViewTableInterfaceName = "Keel.Abstractions.Views.IViewTable";
    private const string ViewTableClassName = "KeelViews";
    private const string KeyedViewTableInterfaceName = "Keel.Abstractions.Views.IKeyedViewTable";
    private const string KeyedViewTableClassName = "KeelKeyedViews";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // A type only matters when it has a base list: IViewModel, IFragment and IWindowViewModel are interfaces,
        // so a class without one cannot implement any of them. The semantic model then tells which one it is.
        var types = context.SyntaxProvider
          .CreateSyntaxProvider(
            static (node, _) => node is TypeDeclarationSyntax { BaseList.Types.Count: > 0 },
            static (syntax, cancellationToken) => TypeModel(syntax, cancellationToken))
          .Where(static model => model is not null)
          .Select(static (model, _) => model!)
          .Collect();

        var routes = context.SyntaxProvider
          .ForAttributeWithMetadataName(
            RouteAttributeName,
            static (node, _) => node is TypeDeclarationSyntax,
            static (attribute, _) => RouteModel(attribute, isDialog: false))
          .Where(static model => model is not null)
          .Select(static (model, _) => model!)
          .Collect();

        var dialogs = context.SyntaxProvider
          .ForAttributeWithMetadataName(
            DialogAttributeName,
            static (node, _) => node is TypeDeclarationSyntax,
            static (attribute, _) => RouteModel(attribute, isDialog: true))
          .Where(static model => model is not null)
          .Select(static (model, _) => model!)
          .Collect();

        var views = context.SyntaxProvider
          .ForAttributeWithMetadataName(
            ViewAttributeName,
            static (node, _) => node is TypeDeclarationSyntax,
            static (attribute, _) => ViewModel(attribute))
          .Where(static model => model is not null)
          .Select(static (model, _) => model!)
          .Collect();

        // The container type is a reference, not a compilation: a source edit elsewhere in the project does not
        // invalidate this check.
        var hasServiceCollection = context.MetadataReferencesProvider
          .Collect()
          .Select(static (references, _) => HasServiceCollection(references));

        var all = types
          .Combine(routes)
          .Combine(dialogs.Combine(views))
          .Combine(hasServiceCollection);

        context.RegisterSourceOutput(
          all,
          static (productionContext, data) =>
          {
              var (((registeredTypes, routeCandidates), (dialogCandidates, registeredViews)), hasDi) = data;

              Emit(productionContext, CreateModel(registeredTypes, routeCandidates, dialogCandidates, registeredViews, hasDi));
          });
    }

    private static RegistrationModel? CreateModel(
      EquatableArray<RegisteredType> types,
      EquatableArray<RouteCandidate> routes,
      EquatableArray<RouteCandidate> dialogs,
      EquatableArray<RegisteredView> views,
      bool hasServiceCollection)
    {
        // Without a reference to DI there is nothing to register: such a consumer builds the container itself.
        if (!hasServiceCollection)
        {
            return null;
        }

        var (usableRoutes, routeDiagnostics) = Resolve(routes, isDialog: false);
        var (usableDialogs, dialogDiagnostics) = Resolve(dialogs, isDialog: true);
        var keyDiagnostics = views
          .Where(view => view.Key is not null)
          .GroupBy(view => view.Key!, StringComparer.Ordinal)
          .Where(group => group.Count() > 1)
          .Select(group => new RouteDiagnostic(
            RouteDiagnosticKind.ViewKeyIsRepeated,
            group.Key,
            group.First().ViewModelType,
            group.First().Source))
          .ToList();

        return new RegistrationModel(
          EquatableArray.Create(types
              .GroupBy(type => type.Name, StringComparer.Ordinal)
              .Select(group => group.First())
              .OrderBy(type => type.Name, StringComparer.Ordinal)),
          usableRoutes,
          usableDialogs,
          EquatableArray.Create(views
              .GroupBy(view => view.ViewModelType, StringComparer.Ordinal)
              .Select(group => group.First())
              .OrderBy(view => view.ViewModelType, StringComparer.Ordinal)),
          EquatableArray.Create(routeDiagnostics.Concat(dialogDiagnostics).Concat(keyDiagnostics)));
    }

    private static RegisteredType? TypeModel(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        if (context.SemanticModel.GetDeclaredSymbol(context.Node, cancellationToken) is not INamedTypeSymbol type
          || !IsCandidate(type)
          || !IsAccessible(type))
        {
            return null;
        }

        var name = FullyQualified(type);

        if (Implements(type, WindowViewModelName))
        {
            return new RegisteredType(name, RegistrationKind.WindowViewModel);
        }

        if (Implements(type, ViewModelName))
        {
            return new RegisteredType(name, RegistrationKind.ViewModel);
        }

        return Implements(type, FragmentName) ? new RegisteredType(name, RegistrationKind.Fragment) : null;
    }

    private static RouteCandidate? RouteModel(GeneratorAttributeSyntaxContext context, bool isDialog)
    {
        if (context.TargetSymbol is not INamedTypeSymbol type
          || !IsCandidate(type)
          || !IsAccessible(type))
        {
            return null;
        }

        var attribute = context.Attributes.FirstOrDefault();

        if (attribute is null
          || attribute.ConstructorArguments.Length != 1
          || attribute.ConstructorArguments[0].Value is not string route)
        {
            return null;
        }

        var target = isDialog ? DialogSourceName : ViewModelName;
        var error = Implements(type, target)
          ? RouteError.None
          : isDialog ? RouteError.NotADialog : RouteError.NotAScreen;

        return new RouteCandidate(
          route,
          FullyQualified(type),
          TypeWriter.DisplayName(type),
          error,
          SourceSpanOf(type));
    }

    private static RegisteredView? ViewModel(GeneratorAttributeSyntaxContext context)
    {
        if (context.TargetSymbol is not INamedTypeSymbol type
          || !IsCandidate(type)
          || !IsAccessible(type))
        {
            return null;
        }

        var attribute = context.Attributes.FirstOrDefault();

        if (attribute is null
          || attribute.ConstructorArguments.Length != 1
          || attribute.ConstructorArguments[0].Value is not INamedTypeSymbol view
          || view.TypeKind != TypeKind.Class
          || view.IsGenericType
          || !IsAccessible(view))
        {
            return null;
        }

        var key = attribute.NamedArguments
          .Where(argument => argument.Key == "Key")
          .Select(argument => argument.Value.Value as string)
          .FirstOrDefault();

        return new RegisteredView(
          FullyQualified(type),
          FullyQualified(view),
          string.IsNullOrWhiteSpace(key) ? null : key,
          SourceSpanOf(type));
    }

    private static (EquatableArray<RouteEntry> Entries, List<RouteDiagnostic> Diagnostics) Resolve(
      EquatableArray<RouteCandidate> candidates,
      bool isDialog)
    {
        List<RouteEntry> entries = [];
        List<RouteDiagnostic> diagnostics = [];
        Dictionary<string, string> owners = new(StringComparer.Ordinal);

        foreach (var candidate in candidates)
        {
            switch (candidate.Error)
            {
                case RouteError.NotAScreen:
                    diagnostics.Add(new RouteDiagnostic(
                      RouteDiagnosticKind.RouteIsNotAScreen,
                      candidate.Route,
                      candidate.DisplayName,
                      candidate.Source));
                    continue;
                case RouteError.NotADialog:
                    diagnostics.Add(new RouteDiagnostic(
                      RouteDiagnosticKind.DialogIsNotADialog,
                      candidate.Route,
                      candidate.DisplayName,
                      candidate.Source));
                    continue;
            }

            if (owners.TryGetValue(candidate.Route, out var owner))
            {
                diagnostics.Add(new RouteDiagnostic(
                  isDialog ? RouteDiagnosticKind.DialogRouteIsRepeated : RouteDiagnosticKind.RouteIsRepeated,
                  candidate.Route,
                  owner,
                  candidate.Source));
                continue;
            }

            owners[candidate.Route] = candidate.TypeName;
            entries.Add(new RouteEntry(candidate.Route, candidate.TypeName));
        }

        return (
          EquatableArray.Create(entries.OrderBy(entry => entry.Route, StringComparer.Ordinal)),
          diagnostics);
    }

    private static bool IsCandidate(INamedTypeSymbol type)
    {
        return type.TypeKind == TypeKind.Class
          && !type.IsAbstract
          && !type.IsStatic
          && !type.IsGenericType
          && !type.IsImplicitlyDeclared
          && !type.IsFileLocal;
    }

    /// <summary>
    /// The generated code is in the same assembly, so everything except a private or protected type can be
    /// named from it; a nested type must be reachable through its containers as well.
    /// </summary>
    private static bool IsAccessible(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.ContainingType)
        {
            if (current.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal))
            {
                return false;
            }
        }

        return true;
    }

    private static bool Implements(INamedTypeSymbol type, string interfaceName)
    {
        return type.AllInterfaces.Any(candidate =>
          candidate.ToDisplayString() == interfaceName
          || candidate.OriginalDefinition.ToDisplayString() == interfaceName
          || candidate.OriginalDefinition.MetadataName == interfaceName);
    }

    private static string FullyQualified(INamedTypeSymbol type) =>
      type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    private static SourceSpan? SourceSpanOf(INamedTypeSymbol type)
    {
        var location = type.Locations.FirstOrDefault(candidate => candidate.IsInSource);
        var tree = location?.SourceTree;

        if (location is null || tree is null)
        {
            return null;
        }

        var lineSpan = location.GetLineSpan();

        return new SourceSpan(
          tree.FilePath ?? lineSpan.Path,
          location.SourceSpan.Start,
          location.SourceSpan.Length,
          lineSpan.StartLinePosition.Line,
          lineSpan.StartLinePosition.Character,
          lineSpan.EndLinePosition.Line,
          lineSpan.EndLinePosition.Character);
    }

    private static bool HasServiceCollection(ImmutableArray<MetadataReference> references)
    {
        foreach (var reference in references)
        {
            var path = reference.Display ?? (reference as PortableExecutableReference)?.FilePath;

            if (path is null)
            {
                continue;
            }

            var name = System.IO.Path.GetFileNameWithoutExtension(path);

            if (name.Equals("Microsoft.Extensions.DependencyInjection", StringComparison.Ordinal)
              || name.Equals("Microsoft.Extensions.DependencyInjection.Abstractions", StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private static void Emit(SourceProductionContext context, RegistrationModel? model)
    {
        if (model is null)
        {
            return;
        }

        foreach (var diagnostic in model.Diagnostics)
        {
            var descriptor = diagnostic.Kind switch
            {
                RouteDiagnosticKind.RouteIsRepeated => Diagnostics.RouteIsRepeated,
                RouteDiagnosticKind.RouteIsNotAScreen => Diagnostics.RouteIsNotAScreen,
                RouteDiagnosticKind.DialogRouteIsRepeated => Diagnostics.DialogRouteIsRepeated,
                RouteDiagnosticKind.DialogIsNotADialog => Diagnostics.DialogIsNotADialog,
                RouteDiagnosticKind.ViewKeyIsRepeated => Diagnostics.ViewKeyIsRepeated,
                _ => Diagnostics.DialogIsNotADialog,
            };

            context.ReportDiagnostic(Diagnostic.Create(
              descriptor,
              ToLocation(diagnostic.Source),
              diagnostic.Route,
              diagnostic.Argument));
        }

        var source = new StringBuilder();

        source.AppendLine("// <auto-generated/>");
        source.AppendLine("#nullable enable");
        source.AppendLine();
        source.Append("namespace ").Append(Namespace).AppendLine(";");
        source.AppendLine();
        source.AppendLine("/// <summary>");
        source.AppendLine("/// View models and fragments of this assembly, registered at compile time.");
        source.AppendLine("/// </summary>");
        source.Append("internal sealed class ").Append(ClassName).Append(" : global::").Append(InterfaceName).AppendLine();
        source.AppendLine("{");
        source.AppendLine("    /// <summary>");
        source.AppendLine("    /// The single instance: the registration holds no state.");
        source.AppendLine("    /// </summary>");
        source.Append("    public static ").Append(ClassName).AppendLine(" Instance { get; } = new();");
        source.AppendLine();
        source.AppendLine("    /// <inheritdoc />");

        foreach (var view in model.Views)
        {
            source.Append("    [global::System.Diagnostics.CodeAnalysis.DynamicDependency(global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicConstructors, typeof(")
              .Append(view.ViewType)
              .AppendLine("))]");
        }

        source.AppendLine("    public global::System.Collections.Generic.IReadOnlyList<global::System.Type> Register(");
        source.AppendLine("      global::Microsoft.Extensions.DependencyInjection.IServiceCollection services)");
        source.AppendLine("    {");
        source.AppendLine("        global::System.ArgumentNullException.ThrowIfNull(services);");
        source.AppendLine();

        foreach (var type in model.Types)
        {
            WriteRegistration(source, type);
        }

        // Added, not tried: the container of an application holds the empty tables from AddKeel already, and the
        // last registration answers a lookup — the generated table has to win over the fallback.
        WriteTableRegistration(source, RouteTableInterfaceName, RouteTableClassName, model.Routes.Count > 0);
        WriteTableRegistration(source, DialogTableInterfaceName, DialogTableClassName, model.Dialogs.Count > 0);
        WriteTableRegistration(source, ViewTableInterfaceName, ViewTableClassName, model.Views.Count > 0);
        WriteTableRegistration(
          source,
          KeyedViewTableInterfaceName,
          KeyedViewTableClassName,
          model.Views.Any(view => view.Key is not null));

        WriteReturn(source, model.Types);

        source.AppendLine("    }");

        WriteTable(source, RouteTableInterfaceName, RouteTableClassName, model.Routes);
        WriteTable(source, DialogTableInterfaceName, DialogTableClassName, model.Dialogs);
        WriteViewTable(source, model.Views);
        WriteKeyedViewTable(source, model.Views);

        source.AppendLine("}");

        context.AddSource(ClassName + ".g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }

    private static void WriteViewTable(StringBuilder source, EquatableArray<RegisteredView> views)
    {
        if (views.Count == 0)
        {
            return;
        }

        source.AppendLine();
        source.AppendLine("    /// <summary>Views declared with [View]: the model type and the view behind it.</summary>");
        source.Append("    internal sealed class ").Append(ViewTableClassName).Append(" : global::").Append(ViewTableInterfaceName).AppendLine();
        source.AppendLine("    {");
        source.AppendLine("        /// <summary>The single instance: the table holds no state.</summary>");
        source.Append("        public static ").Append(ViewTableClassName).AppendLine(" Instance { get; } = new();");
        source.AppendLine();
        source.AppendLine("        /// <inheritdoc />");
        source.AppendLine("        public bool TryResolve(");
        source.AppendLine("            global::System.Type viewModelType,");
        source.AppendLine("            [global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(");
        source.AppendLine("                global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicConstructors)]");
        source.AppendLine("            out global::System.Type viewType)");
        source.AppendLine("        {");

        foreach (var view in views)
        {
            source.Append("            if (viewModelType == typeof(").Append(view.ViewModelType).AppendLine("))");
            source.AppendLine("            {");
            source.Append("                viewType = typeof(").Append(view.ViewType).AppendLine(");");
            source.AppendLine("                return true;");
            source.AppendLine("            }");
        }

        source.AppendLine();
        source.AppendLine("            viewType = null!;");
        source.AppendLine("            return false;");
        source.AppendLine("        }");
        source.AppendLine("    }");
    }

    private static void WriteKeyedViewTable(StringBuilder source, EquatableArray<RegisteredView> views)
    {
        var keyed = views
          .Where(view => view.Key is not null)
          .OrderBy(view => view.Key, StringComparer.Ordinal)
          .ToArray();

        if (keyed.Length == 0)
        {
            return;
        }

        source.AppendLine();
        source.AppendLine("    /// <summary>Pairs declared with a key: the key, the model type and the view type.</summary>");
        source.Append("    internal sealed class ").Append(KeyedViewTableClassName).Append(" : global::").Append(KeyedViewTableInterfaceName).AppendLine();
        source.AppendLine("    {");
        source.AppendLine("        /// <summary>The single instance: the table holds no state.</summary>");
        source.Append("        public static ").Append(KeyedViewTableClassName).AppendLine(" Instance { get; } = new();");
        source.AppendLine();
        source.AppendLine("        /// <inheritdoc />");
        source.AppendLine("        public bool TryResolve(");
        source.AppendLine("            string key,");
        source.AppendLine("            [global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(");
        source.AppendLine("                global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicConstructors)]");
        source.AppendLine("            out global::System.Type viewModelType,");
        source.AppendLine("            [global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(");
        source.AppendLine("                global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicConstructors)]");
        source.AppendLine("            out global::System.Type viewType)");
        source.AppendLine("        {");
        source.AppendLine("            switch (key)");
        source.AppendLine("            {");

        foreach (var view in keyed)
        {
            source.Append("                case ").Append(SymbolDisplay.FormatLiteral(view.Key!, quote: true)).AppendLine(":");
            source.Append("                    viewModelType = typeof(").Append(view.ViewModelType).AppendLine(");");
            source.Append("                    viewType = typeof(").Append(view.ViewType).AppendLine(");");
            source.AppendLine("                    return true;");
        }

        source.AppendLine("            }");
        source.AppendLine();
        source.AppendLine("            viewModelType = null!;");
        source.AppendLine("            viewType = null!;");
        source.AppendLine("            return false;");
        source.AppendLine("        }");
        source.AppendLine("    }");
    }

    private static void WriteTableRegistration(
      StringBuilder source,
      string interfaceName,
      string className,
      bool present)
    {
        if (!present)
        {
            return;
        }

        source.AppendLine("        global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions.AddSingleton<");
        source.Append("            global::").Append(interfaceName).Append(", ").Append(className).AppendLine(">(services);");
        source.AppendLine();
    }

    /// <summary>
    /// Writes a table of the assembly as a <c>switch</c> over string literals: no dictionary, no reflection, and
    /// a trimmed build keeps exactly the routes the application declared.
    /// </summary>
    private static void WriteTable(
      StringBuilder source,
      string interfaceName,
      string className,
      EquatableArray<RouteEntry> routes)
    {
        if (routes.Count == 0)
        {
            return;
        }

        source.AppendLine();
        source.AppendLine("    /// <summary>Names declared with an attribute: the text a caller asks for and the type behind it.</summary>");
        source.Append("    internal sealed class ").Append(className).Append(" : global::").Append(interfaceName).AppendLine();
        source.AppendLine("    {");
        source.AppendLine("        /// <summary>The single instance: the table holds no state.</summary>");
        source.Append("        public static ").Append(className).AppendLine(" Instance { get; } = new();");
        source.AppendLine();
        source.AppendLine("        /// <inheritdoc />");
        source.AppendLine("        public bool TryResolve(");
        source.AppendLine("            string route,");
        source.AppendLine("            [global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(");
        source.AppendLine("                global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicConstructors)]");
        source.AppendLine("            out global::System.Type viewModelType)");
        source.AppendLine("        {");
        source.AppendLine("            switch (route)");
        source.AppendLine("            {");

        foreach (var route in routes)
        {
            source.Append("                case ").Append(SymbolDisplay.FormatLiteral(route.Route, quote: true)).AppendLine(":");
            source.Append("                    viewModelType = typeof(").Append(route.TypeName).AppendLine(");");
            source.AppendLine("                    return true;");
        }

        source.AppendLine("            }");
        source.AppendLine();
        source.AppendLine("            viewModelType = null!;");
        source.AppendLine("            return false;");
        source.AppendLine("        }");
        source.AppendLine("    }");
    }

    private static void WriteRegistration(StringBuilder source, RegisteredType type)
    {
        source.AppendLine("        global::Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAdd(");
        source.AppendLine("            services,");
        source.AppendLine("            new global::Microsoft.Extensions.DependencyInjection.ServiceDescriptor(");

        source.Append("                typeof(").Append(type.Name).AppendLine("),");

        if (type.Kind == RegistrationKind.ViewModel)
        {
            source.Append("                typeof(").Append(type.Name).AppendLine("),");
            source.Append("                global::Microsoft.Extensions.DependencyInjection.ServiceLifetime.Scoped));");
            source.AppendLine();

            return;
        }

        var (helper, lifetime) = type.Kind == RegistrationKind.WindowViewModel
          ? ("CreateWindowViewModel", "Singleton")
          : ("CreateFragment", "Transient");

        source.Append("                static provider => global::").Append(HelpersName).Append('.').Append(helper)
          .Append("(provider, typeof(").Append(type.Name).AppendLine(")),");
        source.Append("                global::Microsoft.Extensions.DependencyInjection.ServiceLifetime.").Append(lifetime).AppendLine("));");
        source.AppendLine();
    }

    /// <summary>
    /// The list a data template is built from: the same filter the assembly scan applies — a screen or a
    /// fragment, but not a root window view model, which the application binds by name.
    /// </summary>
    private static void WriteReturn(StringBuilder source, EquatableArray<RegisteredType> types)
    {
        var renderable = types.Where(type => type.Kind != RegistrationKind.WindowViewModel).ToArray();

        if (renderable.Length == 0)
        {
            source.AppendLine("        return global::System.Array.Empty<global::System.Type>();");
            return;
        }

        source.AppendLine("        return");
        source.AppendLine("        [");

        foreach (var type in renderable)
        {
            source.Append("            typeof(").Append(type.Name).AppendLine("),");
        }

        source.AppendLine("        ];");
    }

    private enum RegistrationKind
    {
        ViewModel,
        Fragment,
        WindowViewModel,
    }

    private enum RouteError
    {
        None,
        NotAScreen,
        NotADialog,
    }

    private enum RouteDiagnosticKind
    {
        RouteIsRepeated,
        RouteIsNotAScreen,
        DialogRouteIsRepeated,
        DialogIsNotADialog,
        ViewKeyIsRepeated,
    }

    /// <summary>
    /// One registered type: the name to write and how the container builds it.
    /// </summary>
    private sealed record RegisteredType(string Name, RegistrationKind Kind);

    private sealed record RegistrationModel(
      EquatableArray<RegisteredType> Types,
      EquatableArray<RouteEntry> Routes,
      EquatableArray<RouteEntry> Dialogs,
      EquatableArray<RegisteredView> Views,
      EquatableArray<RouteDiagnostic> Diagnostics);

    /// <summary>One <c>[View]</c> pair of the assembly.</summary>
    private sealed record RegisteredView(
      string ViewModelType,
      string ViewType,
      string? Key,
      SourceSpan? Source);

    /// <summary>One usable route: the text and the type behind it.</summary>
    private sealed record RouteEntry(string Route, string TypeName);

    /// <summary>A route found in source and what its declaration says about it.</summary>
    private sealed record RouteCandidate(
      string Route,
      string TypeName,
      string DisplayName,
      RouteError Error,
      SourceSpan? Source);

    /// <summary>A diagnostic that can be reported by the output step without keeping a symbol or syntax node.</summary>
    private sealed record RouteDiagnostic(
      RouteDiagnosticKind Kind,
      string Route,
      string? Argument,
      SourceSpan? Source);

    /// <summary>A file and a span a Roslyn <see cref="Location"/> can be recreated from.</summary>
    private sealed record SourceSpan(
      string FilePath,
      int Start,
      int Length,
      int StartLine,
      int StartCharacter,
      int EndLine,
      int EndCharacter);

    private static Location ToLocation(SourceSpan? span) => span is null
      ? Location.None
      : Location.Create(
        span.FilePath,
        new TextSpan(span.Start, span.Length),
        new LinePositionSpan(
          new LinePosition(span.StartLine, span.StartCharacter),
          new LinePosition(span.EndLine, span.EndCharacter)));
}
