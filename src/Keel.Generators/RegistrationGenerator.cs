using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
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

        return new RegistrationModel(types
          .OrderBy(type => type.Name, StringComparer.Ordinal)
          .ToImmutableArray());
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
        source.AppendLine("    public global::System.Collections.Generic.IReadOnlyList<global::System.Type> Register(");
        source.AppendLine("      global::Microsoft.Extensions.DependencyInjection.IServiceCollection services)");
        source.AppendLine("    {");
        source.AppendLine("        global::System.ArgumentNullException.ThrowIfNull(services);");
        source.AppendLine();

        foreach (var type in model.Types)
        {
            WriteRegistration(source, type);
        }

        WriteReturn(source, model.Types);

        source.AppendLine("    }");
        source.AppendLine("}");

        context.AddSource(ClassName + ".g.cs", SourceText.From(source.ToString(), Encoding.UTF8));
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

    private sealed record RegistrationModel(ImmutableArray<RegisteredType> Types);
}
