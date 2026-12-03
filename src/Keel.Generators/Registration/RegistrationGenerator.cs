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
    private const string NameViewResolverName = "Keel.Abstractions.Views.INameViewResolver";
    private const string NameViewResolverClassName = "KeelNames";
    private const string ModuleAttributeName = "Keel.Attributes.KeelModuleAttribute";
    private const string ModuleTableInterfaceName = "Keel.Abstractions.Modules.IKeelModuleTable";
    private const string ModuleTableClassName = "KeelModules";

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

        var namedViews = context.SyntaxProvider
          .CreateSyntaxProvider(
            static (node, _) => node is ClassDeclarationSyntax { Identifier.ValueText: var name }
              && name.EndsWith("View", StringComparison.Ordinal)
              && !name.EndsWith("ViewModel", StringComparison.Ordinal),
            static (syntaxContext, token) => NamedView(syntaxContext, token))
          .Where(static model => model is not null)
          .Select(static (model, _) => model!)
          .Collect();

        var modules = context.SyntaxProvider
          .ForAttributeWithMetadataName(
            ModuleAttributeName,
            static (node, _) => node is TypeDeclarationSyntax,
            static (attribute, _) => ModuleModel(attribute))
          .Where(static model => model is not null)
          .Select(static (model, _) => model!)
          .Collect();

        // The container type is a reference, not a compilation: a source edit elsewhere in the project does not
        // invalidate this check.
        var hasServiceCollection = context.MetadataReferencesProvider
          .Collect()
          .Select(static (references, _) => HasServiceCollection(references));

        var assemblyModules = context.SyntaxProvider
          .CreateSyntaxProvider(
            static (node, _) => node is AttributeListSyntax { Target: { } target }
              && target.Identifier.IsKind(SyntaxKind.AssemblyKeyword),
            static (syntaxContext, token) => AssemblyModulesOf(syntaxContext, token))
          .Where(static modules => modules.Count > 0)
          .Collect()
          .Select(static (modules, _) => EquatableArray.Create(modules
            .SelectMany(module => module)
            .Distinct()
            .OrderBy(module => module.Name, StringComparer.Ordinal)));

        var all = types
          .Combine(routes)
          .Combine(dialogs.Combine(views))
          .Combine(modules)
          .Combine(namedViews)
          .Combine(hasServiceCollection)
          .Combine(assemblyModules);

        context.RegisterSourceOutput(
          all,
          static (productionContext, data) =>
          {
              var ((((((registeredTypes, routeCandidates), (dialogCandidates, registeredViews)), moduleCandidates), namedViewCandidates), hasDi), assemblyModuleCandidates) = data;

              Emit(productionContext, CreateModel(
                registeredTypes,
                routeCandidates,
                dialogCandidates,
                registeredViews,
                moduleCandidates,
                namedViewCandidates,
                hasDi,
                assemblyModuleCandidates));
          });
    }

    private static RegistrationModel? CreateModel(
      EquatableArray<RegisteredType> types,
      EquatableArray<RouteCandidate> routes,
      EquatableArray<RouteCandidate> dialogs,
      EquatableArray<RegisteredView> views,
      EquatableArray<ModuleCandidate> modules,
      EquatableArray<NamedViewCandidate> namedViews,
      bool hasServiceCollection,
      EquatableArray<AssemblyModule> assemblyModules)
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

        var (usableModules, moduleDiagnostics) = ResolveModules(modules);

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
          usableModules,
          namedViews,
          assemblyModules,
          EquatableArray.Create(routeDiagnostics.Concat(dialogDiagnostics).Concat(keyDiagnostics).Concat(moduleDiagnostics)));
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

    private static NamedViewCandidate? NamedView(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        if (context.SemanticModel.GetDeclaredSymbol(context.Node, cancellationToken) is not INamedTypeSymbol type
          || type.TypeKind != TypeKind.Class
          || type.IsAbstract
          || type.IsStatic
          || type.IsGenericType
          || type.IsFileLocal
          || !type.Name.EndsWith("View", StringComparison.Ordinal)
          || type.Name.EndsWith("ViewModel", StringComparison.Ordinal)
          || !IsAccessible(type))
        {
            return null;
        }

        return new NamedViewCandidate(type.Name, FullyQualified(type));
    }

    private static ModuleCandidate? ModuleModel(GeneratorAttributeSyntaxContext context)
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
          || attribute.ConstructorArguments[0].Value is not string name
          || string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var dependsOn = attribute.NamedArguments
          .Where(argument => argument.Key == "DependsOn")
          .SelectMany(argument => argument.Value.Values)
          .Select(value => value.Value as string)
          .Where(value => !string.IsNullOrWhiteSpace(value))
          .Select(value => value!)
          .ToArray();

        var hasParameterlessConstructor = type.InstanceConstructors.Any(constructor =>
          constructor.Parameters.Length == 0
          && constructor.DeclaredAccessibility == Accessibility.Public);

        return new ModuleCandidate(
          name,
          FullyQualified(type),
          TypeWriter.DisplayName(type),
          Implements(type, "Keel.Abstractions.Modules.IKeelModule"),
          hasParameterlessConstructor,
          EquatableArray.Create(dependsOn),
          SourceSpanOf(type));
    }

    private static (EquatableArray<ModuleEntry> Entries, List<RouteDiagnostic> Diagnostics) ResolveModules(
      EquatableArray<ModuleCandidate> candidates)
    {
        List<ModuleEntry> entries = [];
        List<RouteDiagnostic> diagnostics = [];
        Dictionary<string, ModuleCandidate> byName = new(StringComparer.Ordinal);

        foreach (var candidate in candidates.OrderBy(candidate => candidate.DisplayName, StringComparer.Ordinal))
        {
            if (!candidate.IsModule)
            {
                diagnostics.Add(new RouteDiagnostic(
                  RouteDiagnosticKind.ModuleIsNotAModule,
                  candidate.Name,
                  candidate.DisplayName,
                  candidate.Source));

                continue;
            }

            if (!candidate.HasParameterlessConstructor)
            {
                diagnostics.Add(new RouteDiagnostic(
                  RouteDiagnosticKind.ModuleNeedsParameterlessConstructor,
                  candidate.Name,
                  candidate.DisplayName,
                  candidate.Source));

                continue;
            }

            if (byName.TryGetValue(candidate.Name, out var owner))
            {
                diagnostics.Add(new RouteDiagnostic(
                  RouteDiagnosticKind.ModuleNameIsRepeated,
                  candidate.Name,
                  owner.DisplayName,
                  candidate.Source));

                continue;
            }

            byName.Add(candidate.Name, candidate);
        }

        foreach (var candidate in byName.Values)
        {
            foreach (var dependency in candidate.DependsOn)
            {
                if (!byName.ContainsKey(dependency))
                {
                    diagnostics.Add(new RouteDiagnostic(
                      RouteDiagnosticKind.ModuleDependencyMissing,
                      candidate.Name,
                      dependency,
                      candidate.Source));
                }
            }
        }

        HashSet<string> visiting = new(StringComparer.Ordinal);
        HashSet<string> visited = new(StringComparer.Ordinal);
        List<string> path = [];

        foreach (var candidate in byName.Values.OrderBy(candidate => candidate.DisplayName, StringComparer.Ordinal))
        {
            visit(candidate);
        }

        return (EquatableArray.Create(entries), diagnostics);

        bool visit(ModuleCandidate candidate)
        {
            if (visited.Contains(candidate.Name))
            {
                return true;
            }

            if (!visiting.Add(candidate.Name))
            {
                diagnostics.Add(new RouteDiagnostic(
                  RouteDiagnosticKind.ModuleDependencyCycle,
                  candidate.Name,
                  string.Join(" -> ", path.Append(candidate.Name)),
                  candidate.Source));

                return false;
            }

            path.Add(candidate.Name);

            foreach (var dependency in candidate.DependsOn)
            {
                if (byName.TryGetValue(dependency, out var next) && !visit(next))
                {
                    path.RemoveAt(path.Count - 1);
                    visiting.Remove(candidate.Name);

                    return false;
                }
            }

            path.RemoveAt(path.Count - 1);
            visiting.Remove(candidate.Name);
            visited.Add(candidate.Name);
            entries.Add(new ModuleEntry(candidate.Name, candidate.TypeName));

            return true;
        }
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
                RouteDiagnosticKind.ModuleNameIsRepeated => Diagnostics.ModuleNameIsRepeated,
                RouteDiagnosticKind.ModuleDependencyMissing => Diagnostics.ModuleDependencyMissing,
                RouteDiagnosticKind.ModuleDependencyCycle => Diagnostics.ModuleDependencyCycle,
                RouteDiagnosticKind.ModuleIsNotAModule => Diagnostics.ModuleIsNotAModule,
                RouteDiagnosticKind.ModuleNeedsParameterlessConstructor => Diagnostics.ModuleNeedsParameterlessConstructor,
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
        WriteTableRegistration(
          source,
          ModuleTableInterfaceName,
          ModuleTableClassName,
          model.Modules.Count > 0);
        WriteTableRegistration(
          source,
          NameViewResolverName,
          NameViewResolverClassName,
          model.Views.Count > 0 || model.NamedViews.Count > 0);

        WriteReturn(source, model.Types);

        source.AppendLine("    }");

        WriteTable(source, RouteTableInterfaceName, RouteTableClassName, model.Routes);
        WriteTable(source, DialogTableInterfaceName, DialogTableClassName, model.Dialogs);
        WriteModuleTable(source, model.Modules);
        WriteViewTable(source, model.Views);
        WriteKeyedViewTable(source, model.Views);
        WriteNameViewResolver(source, model.Types, model.Views, model.NamedViews);

        source.AppendLine("}");

        WriteModuleExtensions(source, model.Modules, model.AssemblyModules);

        context.AddSource(ClassName + ".g.cs", SourceText.From(source.ToString(), Encoding.UTF8));

        WriteAssemblyModuleExtensions(context, model.Modules, model.AssemblyModules);
    }

    private static void WriteNameViewResolver(
      StringBuilder source,
      EquatableArray<RegisteredType> types,
      EquatableArray<RegisteredView> views,
      EquatableArray<NamedViewCandidate> namedViews)
    {
        var entries = new Dictionary<string, NamedViewEntry>(StringComparer.Ordinal);
        var ambiguous = new HashSet<string>(StringComparer.Ordinal);

        void addEntry(string viewModelType, string viewType)
        {
            var displayName = viewModelType.StartsWith("global::", StringComparison.Ordinal)
              ? viewModelType.Substring("global::".Length)
              : viewModelType;
            var lastDot = displayName.LastIndexOf('.');
            var shortName = lastDot < 0 ? displayName : displayName.Substring(lastDot + 1);

            if (!entries.ContainsKey(displayName))
            {
                entries[displayName] = new NamedViewEntry(displayName, viewModelType, viewType);
            }

            if (ambiguous.Contains(shortName) || shortName == displayName)
            {
                return;
            }

            if (entries.TryGetValue(shortName, out var existing) && existing.ViewModelType != viewModelType)
            {
                entries.Remove(shortName);
                ambiguous.Add(shortName);

                return;
            }

            entries[shortName] = new NamedViewEntry(shortName, viewModelType, viewType);
        }

        foreach (var view in views)
        {
            addEntry(view.ViewModelType, view.ViewType);
        }

        var explicitModels = new HashSet<string>(
          views.Select(view => view.ViewModelType),
          StringComparer.Ordinal);

        foreach (var view in namedViews.OrderBy(view => view.Name, StringComparer.Ordinal))
        {
            var prefix = view.Name.Substring(0, view.Name.Length - "View".Length);
            var viewModelName = prefix + "ViewModel";

            var models = types
              .Where(type => type.Kind == RegistrationKind.ViewModel
                && string.Equals(SimpleName(type.Name), viewModelName, StringComparison.Ordinal))
              .ToArray();

            if (models.Length != 1 || explicitModels.Contains(models[0].Name))
            {
                continue;
            }

            var model = models[0];

            addEntry(model.Name, view.TypeName);
        }

        if (entries.Count == 0)
        {
            return;
        }

        var ordered = entries.Values
          .GroupBy(entry => entry.Name, StringComparer.Ordinal)
          .Select(group => group.First())
          .OrderBy(entry => entry.Name, StringComparer.Ordinal)
          .ToArray();

        source.AppendLine();
        source.AppendLine("    /// <summary>Name pairs used by BindByName: [View] first, then XViewModel -> XView.</summary>");
        source.Append("    internal sealed class ").Append(NameViewResolverClassName).Append(" : global::").Append(NameViewResolverName).AppendLine();
        source.AppendLine("    {");
        source.AppendLine("        public static readonly " + NameViewResolverClassName + " Instance = new();");
        source.AppendLine();
        source.AppendLine("        /// <inheritdoc />");
        source.Append("        public global::System.Collections.Generic.IReadOnlyCollection<string> Names { get; } = new string[] { ");
        source.Append(string.Join(", ", ordered.Select(entry => SymbolDisplay.FormatLiteral(entry.Name, quote: true))));
        source.AppendLine(" };");
        source.AppendLine();
        source.AppendLine("        /// <inheritdoc />");
        source.AppendLine("        public bool TryResolve(");
        source.AppendLine("            string name,");
        source.AppendLine("            [global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(");
        source.AppendLine("                global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicConstructors)]");
        source.AppendLine("            out global::System.Type viewModelType,");
        source.AppendLine("            [global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(");
        source.AppendLine("                global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicConstructors)]");
        source.AppendLine("            out global::System.Type viewType)");
        source.AppendLine("        {");
        source.AppendLine("            switch (name)");
        source.AppendLine("            {");

        foreach (var entry in ordered)
        {
            source.Append("                case ").Append(SymbolDisplay.FormatLiteral(entry.Name, quote: true)).AppendLine(":");
            source.Append("                    viewModelType = typeof(").Append(entry.ViewModelType).AppendLine(");");
            source.Append("                    viewType = typeof(").Append(entry.ViewType).AppendLine(");");
            source.AppendLine("                    return true;");
        }

        source.AppendLine("            }");
        source.AppendLine();
        source.AppendLine("            viewModelType = null!;");
        source.AppendLine("            viewType = null!;");
        source.AppendLine("            return false;");
        source.AppendLine("        }");
        source.AppendLine();
        source.AppendLine("        /// <inheritdoc />");
        source.AppendLine("        public bool TryResolve(");
        source.AppendLine("            global::System.Type viewModelType,");
        source.AppendLine("            [global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(");
        source.AppendLine("                global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicConstructors)]");
        source.AppendLine("            out global::System.Type viewType)");
        source.AppendLine("        {");

        foreach (var entry in ordered.GroupBy(entry => entry.ViewModelType, StringComparer.Ordinal).Select(group => group.First()))
        {
            source.Append("            if (viewModelType == typeof(").Append(entry.ViewModelType).AppendLine("))");
            source.AppendLine("            {");
            source.Append("                viewType = typeof(").Append(entry.ViewType).AppendLine(");");
            source.AppendLine("                return true;");
            source.AppendLine("            }");
            source.AppendLine();
        }

        source.AppendLine("            viewType = null!;");
        source.AppendLine("            return false;");
        source.AppendLine("        }");
        source.AppendLine("    }");
    }

    private static string SimpleName(string typeName)
    {
        var index = typeName.LastIndexOf('.');
        return index < 0 ? typeName : typeName.Substring(index + 1);
    }

    private static void WriteModuleTable(StringBuilder source, EquatableArray<ModuleEntry> modules)
    {
        if (modules.Count == 0)
        {
            return;
        }

        source.AppendLine();
        source.AppendLine("    /// <summary>Modules declared with [KeelModule]: the name and the module type.</summary>");
        source.Append("    internal sealed class ").Append(ModuleTableClassName).Append(" : global::").Append(ModuleTableInterfaceName).AppendLine();
        source.AppendLine("    {");
        source.AppendLine("        /// <summary>The single instance: the table holds no state.</summary>");
        source.Append("        public static ").Append(ModuleTableClassName).AppendLine(" Instance { get; } = new();");
        source.AppendLine();
        source.AppendLine("        /// <inheritdoc />");
        source.Append("        public global::System.Collections.Generic.IReadOnlyList<string> Names { get; } = new string[] { ");
        source.Append(string.Join(", ", modules.Select(module => SymbolDisplay.FormatLiteral(module.Name, quote: true))));
        source.AppendLine(" };");
        source.AppendLine();
        source.AppendLine("        /// <inheritdoc />");
        source.AppendLine("        public bool TryResolve(");
        source.AppendLine("            string name,");
        source.AppendLine("            [global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMembers(");
        source.AppendLine("                global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)]");
        source.AppendLine("            out global::System.Type moduleType)");
        source.AppendLine("        {");
        source.AppendLine("            switch (name)");
        source.AppendLine("            {");

        foreach (var module in modules)
        {
            source.Append("                case ").Append(SymbolDisplay.FormatLiteral(module.Name, quote: true)).AppendLine(":");
            source.Append("                    moduleType = typeof(").Append(module.TypeName).AppendLine(");");
            source.AppendLine("                    return true;");
        }

        source.AppendLine("            }");
        source.AppendLine();
        source.AppendLine("            moduleType = null!;");
        source.AppendLine("            return false;");
        source.AppendLine("        }");
        source.AppendLine("    }");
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
        source.Append("        public global::System.Collections.Generic.IReadOnlyCollection<string> Keys { get; } = new string[] { ");
        source.Append(string.Join(", ", keyed.Select(view => SymbolDisplay.FormatLiteral(view.Key!, quote: true))));
        source.AppendLine(" };");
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

    private static EquatableArray<AssemblyModule> AssemblyModulesOf(
      GeneratorSyntaxContext context,
      CancellationToken cancellationToken)
    {
        var attributeType = context.SemanticModel.Compilation.GetTypeByMetadataName(ModuleAttributeName);

        if (attributeType is null)
        {
            return EquatableArray<AssemblyModule>.Empty;
        }

        var modules = context.SemanticModel.Compilation.Assembly.GetAttributes()
          .Where(attribute => SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, attributeType))
          .Select(attribute => attribute.ConstructorArguments.Length == 1
            ? attribute.ConstructorArguments[0].Value as string
            : null)
          .Where(name => !string.IsNullOrWhiteSpace(name))
          .Select(name => new AssemblyModule(name!))
          .Distinct()
          .OrderBy(module => module.Name, StringComparer.Ordinal)
          .ToArray();

        return EquatableArray.Create(modules);
    }

    private static void WriteModuleExtensions(
      StringBuilder source,
      EquatableArray<ModuleEntry> modules,
      EquatableArray<AssemblyModule> assemblyModules)
    {
        if (modules.Count == 0)
        {
            return;
        }

        HashSet<string> assemblyNames = new(assemblyModules.Select(module => module.Name), StringComparer.Ordinal);
        var classModules = modules.Where(module => !assemblyNames.Contains(module.Name)).ToArray();

        if (classModules.Length == 0)
        {
            return;
        }

        source.AppendLine();
        source.AppendLine("/// <summary>Typed entry points for the modules of this assembly.</summary>");
        source.AppendLine("public static class KeelModuleExtensions");
        source.AppendLine("{");

        foreach (var module in classModules)
        {
            var method = ModuleMethodName(module.Name);

            source.Append("    /// <summary>Adds the '").Append(module.Name).AppendLine("' module.</summary>");
            source.Append("    public static global::Microsoft.Extensions.DependencyInjection.IServiceCollection ").Append(method).AppendLine("(");
            source.AppendLine("      this global::Microsoft.Extensions.DependencyInjection.IServiceCollection services)");
            source.Append("      => global::Keel.Extensions.Modules.ModuleServiceCollectionExtensions.AddKeelModule<").Append(module.TypeName).AppendLine(">(services, global::Keel.Generated.KeelRegistration.Instance);");
            source.AppendLine();
        }

        // The last blank line is harmless but keeps the method separation obvious in the generated file.
        source.AppendLine("}");
    }

    private static string ModuleMethodName(string name) => "Add" + ModuleIdentifier(name) + "Module";

    private static string ModuleIdentifier(string name)
    {
        var builder = new StringBuilder(name.Length);

        foreach (var character in name)
        {
            if (char.IsLetterOrDigit(character) || character == '_')
            {
                builder.Append(character);
            }
        }

        if (builder.Length == 0)
        {
            return "Module";
        }

        if (char.IsDigit(builder[0]))
        {
            builder.Insert(0, '_');
        }

        return builder.ToString();
    }

    private static void WriteAssemblyModuleExtensions(
      SourceProductionContext context,
      EquatableArray<ModuleEntry> modules,
      EquatableArray<AssemblyModule> assemblyModules)
    {
        if (assemblyModules.Count == 0)
        {
            return;
        }

        var source = new StringBuilder();
        source.AppendLine("// <auto-generated/>");
        source.AppendLine("#nullable enable");
        source.AppendLine();

        foreach (var assemblyModule in assemblyModules)
        {
            var identifier = ModuleIdentifier(assemblyModule.Name);
            var module = modules.FirstOrDefault(entry => string.Equals(entry.Name, assemblyModule.Name, StringComparison.Ordinal));

            source.Append("namespace Keel.Generated.").Append(identifier).AppendLine();
            source.AppendLine("{");
            source.Append("    /// <summary>Adds the '").Append(assemblyModule.Name).AppendLine("' module.</summary>");
            source.Append("    public static class ").Append(identifier).AppendLine("ModuleExtensions");
            source.AppendLine("    {");
            source.AppendLine("        /// <summary>Adds the module and its generated registration once.</summary>");
            source.Append("        public static global::Microsoft.Extensions.DependencyInjection.IServiceCollection Add").Append(identifier).AppendLine("Module(");
            source.AppendLine("          this global::Microsoft.Extensions.DependencyInjection.IServiceCollection services)");
            source.AppendLine("        {");
            source.AppendLine("            global::System.ArgumentNullException.ThrowIfNull(services);");
            source.AppendLine();
            source.AppendLine("            foreach (var descriptor in services)");
            source.AppendLine("            {");
            source.AppendLine("                if (descriptor.ServiceType == typeof(ModuleMarker))");
            source.AppendLine("                {");
            source.AppendLine("                    return services;");
            source.AppendLine("                }");
            source.AppendLine("            }");
            source.AppendLine();
            source.AppendLine("            global::Microsoft.Extensions.DependencyInjection.ServiceCollectionServiceExtensions.AddSingleton<ModuleMarker>(services);");
            source.AppendLine();

            if (module is null)
            {
                source.AppendLine("            global::Keel.Extensions.DependencyInjection.ServiceCollectionExtensions.AddKeel(");
                source.AppendLine("              services, global::Keel.Generated.KeelRegistration.Instance);");
                source.AppendLine();
                source.AppendLine("            return services;");
            }
            else
            {
                source.Append("            return global::Keel.Extensions.Modules.ModuleServiceCollectionExtensions.AddKeelModule<").Append(module.TypeName).AppendLine(">(");
                source.AppendLine("              services, global::Keel.Generated.KeelRegistration.Instance);");
            }

            source.AppendLine("        }");
            source.AppendLine();
            source.AppendLine("        internal sealed class ModuleMarker;");
            source.AppendLine("    }");
            source.AppendLine("}");
            source.AppendLine();
        }

        context.AddSource(ClassName + ".Modules.g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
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
        source.Append("    internal sealed class ").Append(className).Append(" : global::").Append(interfaceName).AppendLine(", global::Keel.Abstractions.Views.IRouteTableNames");
        source.AppendLine("    {");
        source.AppendLine("        /// <summary>The single instance: the table holds no state.</summary>");
        source.Append("        public static ").Append(className).AppendLine(" Instance { get; } = new();");
        source.AppendLine();
        source.AppendLine("        /// <inheritdoc />");
        source.Append("        public global::System.Collections.Generic.IReadOnlyCollection<string> Routes { get; } = new string[] { ");
        source.Append(string.Join(", ", routes.Select(route => SymbolDisplay.FormatLiteral(route.Route, quote: true))));
        source.AppendLine(" };");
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
        ModuleNameIsRepeated,
        ModuleDependencyMissing,
        ModuleDependencyCycle,
        ModuleIsNotAModule,
        ModuleNeedsParameterlessConstructor,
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
      EquatableArray<ModuleEntry> Modules,
      EquatableArray<NamedViewCandidate> NamedViews,
      EquatableArray<AssemblyModule> AssemblyModules,
      EquatableArray<RouteDiagnostic> Diagnostics);

    /// <summary>One <c>[View]</c> pair of the assembly.</summary>
    private sealed record RegisteredView(
      string ViewModelType,
      string ViewType,
      string? Key,
      SourceSpan? Source);

    private sealed record NamedViewEntry(string Name, string ViewModelType, string ViewType);

    private sealed record NamedViewCandidate(string Name, string TypeName);

    /// <summary>One usable module: the name and the type behind it.</summary>
    private sealed record ModuleEntry(string Name, string TypeName);

    /// <summary>A module named at assembly level; the class behind it is optional.</summary>
    private sealed record AssemblyModule(string Name);

    /// <summary>A module found in source and the dependencies it declares.</summary>
    private sealed record ModuleCandidate(
      string Name,
      string TypeName,
      string DisplayName,
      bool IsModule,
      bool HasParameterlessConstructor,
      EquatableArray<string> DependsOn,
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
