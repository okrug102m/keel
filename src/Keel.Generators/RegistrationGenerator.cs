using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;

namespace Keel.Generators;

/// <summary>
/// Writes the registration of the view models and fragments of the assembly being compiled, so the
/// composition root does not have to find them by reflection.
/// </summary>
/// <remarks>
/// The generated type implements <c>Keel.Abstractions.IKeelRegistration</c> and is named in the base class of
/// the application, which makes trimming and NativeAOT see every screen. Assemblies the compiler cannot see —
/// plugins loaded at run time — still go through <c>AddKeel(assemblies)</c>.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class RegistrationGenerator : IIncrementalGenerator
{
    private const string Namespace = "Keel.Generated";
    private const string ClassName = "KeelRegistration";
    private const string InterfaceName = "Keel.Abstractions.IKeelRegistration";
    private const string ServiceCollectionName = "Microsoft.Extensions.DependencyInjection.IServiceCollection";
    private const string ViewModelName = "Keel.Abstractions.IViewModel";
    private const string FragmentName = "Keel.Abstractions.IFragment";
    private const string WindowViewModelName = "Keel.Abstractions.IWindowViewModel";
    private const string HelpersName = "Keel.Services.RegistrationHelpers";
    private const string RouteAttributeName = "Keel.Attributes.RouteAttribute";
    private const string RouteTableInterfaceName = "Keel.Abstractions.IRouteTable";
    private const string RouteTableClassName = "KeelRoutes";
    private const string DialogAttributeName = "Keel.Attributes.DialogAttribute";
    private const string ViewAttributeName = "Keel.Attributes.ViewAttribute";
    private const string DialogTableInterfaceName = "Keel.Abstractions.IDialogTable";
    private const string DialogTableClassName = "KeelDialogs";
    private const string DialogViewModelName = "Keel.ViewModels.DialogViewModel`1";

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var model = context.CompilationProvider.Select(static (compilation, _) => CreateModel(compilation));

        context.RegisterSourceOutput(model, static (productionContext, model) => Emit(productionContext, model));
    }

    private static RegistrationModel? CreateModel(Compilation compilation)
    {
        // Without a reference to DI there is nothing to register: such a consumer builds the container itself.
        if (compilation.GetTypeByMetadataName(ServiceCollectionName) is null)
        {
            return null;
        }

        var viewModel = compilation.GetTypeByMetadataName(ViewModelName);
        var fragment = compilation.GetTypeByMetadataName(FragmentName);
        var windowViewModel = compilation.GetTypeByMetadataName(WindowViewModelName);

        if (viewModel is null || fragment is null || windowViewModel is null)
        {
            return null;
        }

        List<RegisteredType> types = [];
        CollectNamespace(compilation.Assembly.GlobalNamespace, viewModel, fragment, windowViewModel, types);

        List<RegisteredRoute> routes = [];
        var routeAttribute = compilation.GetTypeByMetadataName(RouteAttributeName);

        if (routeAttribute is not null)
        {
            CollectRoutes(compilation.Assembly.GlobalNamespace, viewModel, routeAttribute, routes);
        }

        List<RegisteredRoute> dialogs = [];
        var dialogAttribute = compilation.GetTypeByMetadataName(DialogAttributeName);
        var dialogViewModel = compilation.GetTypeByMetadataName(DialogViewModelName);

        if (dialogAttribute is not null)
        {
            CollectRoutes(compilation.Assembly.GlobalNamespace, dialogViewModel, dialogAttribute, dialogs);
        }

        // A view is created by its type through the factory, which a trimmer cannot see; the dependency makes the
        // constructors of every declared view part of the registration, so a trimmed or AOT build keeps them.
        List<string> views = [];
        var viewAttribute = compilation.GetTypeByMetadataName(ViewAttributeName);

        if (viewAttribute is not null)
        {
            CollectViews(compilation.Assembly.GlobalNamespace, viewAttribute, views);
        }

        ReportRepeated(routes, Diagnostics.RouteIsRepeated);

        ReportRepeated(dialogs, Diagnostics.DialogRouteIsRepeated);

        return new RegistrationModel(
          types.OrderBy(type => type.Name, StringComparer.Ordinal).ToImmutableArray(),
          routes.OrderBy(route => route.Route, StringComparer.Ordinal).ToImmutableArray(),
          dialogs.OrderBy(dialog => dialog.Route, StringComparer.Ordinal).ToImmutableArray(),
          [.. views.Distinct(StringComparer.Ordinal).OrderBy(view => view, StringComparer.Ordinal)]);
    }

    private static void CollectNamespace(
      INamespaceSymbol @namespace,
      INamedTypeSymbol viewModel,
      INamedTypeSymbol fragment,
      INamedTypeSymbol windowViewModel,
      List<RegisteredType> types)
    {
        foreach (var member in @namespace.GetMembers())
        {
            switch (member)
            {
                case INamespaceSymbol child:
                    CollectNamespace(child, viewModel, fragment, windowViewModel, types);
                    break;
                case INamedTypeSymbol type:
                    CollectType(type, viewModel, fragment, windowViewModel, types);
                    break;
            }
        }
    }

    private static void CollectType(
      INamedTypeSymbol type,
      INamedTypeSymbol viewModel,
      INamedTypeSymbol fragment,
      INamedTypeSymbol windowViewModel,
      List<RegisteredType> types)
    {
        foreach (var nested in type.GetTypeMembers())
        {
            CollectType(nested, viewModel, fragment, windowViewModel, types);
        }

        if (!IsCandidate(type) || !IsAccessible(type))
        {
            return;
        }

        var name = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

        if (Implements(type, windowViewModel))
        {
            types.Add(new RegisteredType(name, RegistrationKind.WindowViewModel));
        }
        else if (Implements(type, viewModel))
        {
            types.Add(new RegisteredType(name, RegistrationKind.ViewModel));
        }
        else if (Implements(type, fragment))
        {
            types.Add(new RegisteredType(name, RegistrationKind.Fragment));
        }
    }

    private static void CollectRoutes(
      INamespaceSymbol @namespace,
      INamedTypeSymbol? targetType,
      INamedTypeSymbol routeAttribute,
      List<RegisteredRoute> routes)
    {
        if (targetType is null)
        {
            return;
        }

        var isDialog = targetType.IsGenericType;

        foreach (var member in @namespace.GetMembers())
        {
            switch (member)
            {
                case INamespaceSymbol child:
                    CollectRoutes(child, targetType, routeAttribute, routes);
                    break;
                case INamedTypeSymbol type:
                    CollectRoute(type, targetType, routeAttribute, routes, isDialog);
                    break;
            }
        }
    }

    private static void CollectRoute(
      INamedTypeSymbol type,
      INamedTypeSymbol targetType,
      INamedTypeSymbol routeAttribute,
      List<RegisteredRoute> routes,
      bool isDialog)
    {
        foreach (var nested in type.GetTypeMembers())
        {
            CollectRoute(nested, targetType, routeAttribute, routes, isDialog);
        }

        var attribute = type.GetAttributes()
          .FirstOrDefault(candidate => SymbolEqualityComparer.Default.Equals(candidate.AttributeClass, routeAttribute));

        if (attribute is null
          || attribute.ConstructorArguments.Length != 1
          || attribute.ConstructorArguments[0].Value is not string route)
        {
            return;
        }

        var location = type.Locations.FirstOrDefault(location => location.IsInSource);

        if (!IsCandidate(type) || !IsAccessible(type))
        {
            return;
        }

        var isTarget = isDialog
          ? DerivesFrom(type, targetType)
          : Implements(type, targetType);

        if (!isTarget)
        {
            routes.Add(new RegisteredRoute(
              route,
              type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
              location,
              isDialog ? Diagnostics.DialogIsNotADialog : Diagnostics.RouteIsNotAScreen,
              TypeWriter.DisplayName(type)));

            return;
        }

        routes.Add(new RegisteredRoute(
          route,
          type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat),
          location,
          Error: null,
          ErrorArgument: null));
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

    private static bool Implements(INamedTypeSymbol type, INamedTypeSymbol @interface)
    {
        return type.AllInterfaces.Contains(@interface, SymbolEqualityComparer.Default);
    }

    /// <summary>Whether <paramref name="type"/> derives from the open generic <paramref name="openType"/>.</summary>
    private static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol openType)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, openType))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Collects the views the assembly declares, as the names a dependency attribute uses.</summary>
    private static void CollectViews(
      INamespaceSymbol @namespace,
      INamedTypeSymbol viewAttribute,
      List<string> views)
    {
        foreach (var member in @namespace.GetMembers())
        {
            switch (member)
            {
                case INamespaceSymbol child:
                    CollectViews(child, viewAttribute, views);
                    break;
                case INamedTypeSymbol type:
                    CollectViews(type, viewAttribute, views);
                    break;
            }
        }
    }

    private static void CollectViews(
      INamedTypeSymbol type,
      INamedTypeSymbol viewAttribute,
      List<string> views)
    {
        foreach (var attribute in type.GetAttributes())
        {
            if (!SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, viewAttribute)
              || attribute.ConstructorArguments.Length != 1
              || attribute.ConstructorArguments[0].Value is not INamedTypeSymbol view
              || view.TypeKind == TypeKind.Error)
            {
                continue;
            }

            views.Add(view.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat));
        }

        foreach (var nested in type.GetTypeMembers())
        {
            CollectViews(nested, viewAttribute, views);
        }
    }

    private static void Emit(SourceProductionContext context, RegistrationModel? model)
    {
        if (model is null)
        {
            return;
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

        foreach (var view in model.ViewTypes)
        {
            source.Append("    [global::System.Diagnostics.CodeAnalysis.DynamicDependency(global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicConstructors, typeof(")
              .Append(view)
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

        var routes = Usable(context, model.Routes);
        var dialogs = Usable(context, model.Dialogs);

        // Added, not tried: the container of an application holds the empty tables from AddKeel already, and the
        // last registration answers a lookup — the generated table has to win over the fallback.
        WriteTableRegistration(source, RouteTableInterfaceName, RouteTableClassName, routes.Length > 0);
        WriteTableRegistration(source, DialogTableInterfaceName, DialogTableClassName, dialogs.Length > 0);

        WriteReturn(source, model.Types);

        source.AppendLine("    }");

        WriteTable(source, RouteTableInterfaceName, RouteTableClassName, routes);
        WriteTable(source, DialogTableInterfaceName, DialogTableClassName, dialogs);

        source.AppendLine("}");

        context.AddSource(ClassName + ".g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
    }

    /// <summary>A route names one thing: the second declaration asking for it is a mistake the build reports.</summary>
    private static void ReportRepeated(List<RegisteredRoute> routes, DiagnosticDescriptor descriptor)
    {
        Dictionary<string, string> owners = new(StringComparer.Ordinal);

        foreach (var route in routes)
        {
            if (route.Error is not null)
            {
                continue;
            }

            if (owners.TryGetValue(route.Route, out var owner))
            {
                route.Error = descriptor;
                route.ErrorArgument = owner;
            }
            else
            {
                owners[route.Route] = route.TypeName;
            }
        }
    }

    /// <summary>Reports the routes that cannot be used and returns the ones that can.</summary>
    private static ImmutableArray<RegisteredRoute> Usable(
      SourceProductionContext context,
      ImmutableArray<RegisteredRoute> routes)
    {
        List<RegisteredRoute> usable = [];

        foreach (var route in routes)
        {
            if (route.Error is { } error)
            {
                context.ReportDiagnostic(Diagnostic.Create(error, route.Location, route.Route, route.ErrorArgument));

                continue;
            }

            usable.Add(route);
        }

        return [.. usable];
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
      ImmutableArray<RegisteredRoute> routes)
    {
        if (routes.Length == 0)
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
    private static void WriteReturn(StringBuilder source, ImmutableArray<RegisteredType> types)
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

    /// <summary>
    /// One registered type: the name to write and how the container builds it.
    /// </summary>
    private sealed record RegisteredType(string Name, RegistrationKind Kind);

    private sealed record RegistrationModel(
      ImmutableArray<RegisteredType> Types,
      ImmutableArray<RegisteredRoute> Routes,
      ImmutableArray<RegisteredRoute> Dialogs,
      ImmutableArray<string> ViewTypes);

    /// <summary>One <c>[Route]</c> of the assembly, or the reason it cannot be used.</summary>
    private sealed record RegisteredRoute(
      string Route,
      string TypeName,
      Location? Location,
      DiagnosticDescriptor? Error,
      string? ErrorArgument)
    {
        public DiagnosticDescriptor? Error { get; set; } = Error;

        public string? ErrorArgument { get; set; } = ErrorArgument;
    }
}
