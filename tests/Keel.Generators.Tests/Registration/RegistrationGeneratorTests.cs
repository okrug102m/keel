using Xunit;

namespace Keel.Generators.Tests;

/// <summary>
/// The registration the application compiles into itself: screen types are known at compile time, so the
/// composition root needs no reflection.
/// </summary>
public class RegistrationGeneratorTests
{
    private const string Source = """
        namespace Sample;

        public sealed class Screen : Keel.ViewModels.ViewModel
        {
        }

        public sealed class Part : Keel.Models.Fragments.Fragment
        {
        }

        public sealed class Shell : Keel.ViewModels.WindowViewModel
        {
            public Shell(Keel.Abstractions.Services.INavigationService navigation)
                : base(navigation)
            {
            }
        }

        public abstract class BaseScreen : Keel.ViewModels.ViewModel
        {
        }

        public static class NotAScreen
        {
        }
        """;

    [Fact]
    public void Registration_DescribesEveryKindOfType()
    {
        var text = GeneratorHarness.Generate(Source, new RegistrationGenerator());

        Assert.Contains("internal sealed class KeelRegistration", text, StringComparison.Ordinal);
        Assert.Contains("KeelRegistration Instance { get; } = new();", text, StringComparison.Ordinal);
        Assert.Contains("typeof(global::Sample.Screen)", text, StringComparison.Ordinal);
        Assert.Contains("ServiceLifetime.Scoped", text, StringComparison.Ordinal);
        Assert.Contains("CreateFragment(provider, typeof(global::Sample.Part))", text, StringComparison.Ordinal);
        Assert.Contains("CreateWindowViewModel(provider, typeof(global::Sample.Shell))", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Registration_SkipsAbstractAndUnrelatedTypes()
    {
        var text = GeneratorHarness.Generate(Source, new RegistrationGenerator());

        Assert.DoesNotContain("BaseScreen", text, StringComparison.Ordinal);
        Assert.DoesNotContain("NotAScreen", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Registration_ReturnsScreensAndFragmentsButNotTheWindow()
    {
        var text = GeneratorHarness.Generate(Source, new RegistrationGenerator());
        var returned = text[text.IndexOf("return", StringComparison.Ordinal)..];

        Assert.Contains("typeof(global::Sample.Screen)", returned, StringComparison.Ordinal);
        Assert.Contains("typeof(global::Sample.Part)", returned, StringComparison.Ordinal);
        Assert.DoesNotContain("Shell", returned, StringComparison.Ordinal);
    }

    [Fact]
    public void Registration_KeepsTheConstructorsOfDeclaredViews()
    {
        const string source = """
            namespace Sample;

            [Keel.Attributes.View(typeof(Sample.ScreenView))]
            public sealed class Screen : Keel.ViewModels.ViewModel
            {
            }

            public sealed class ScreenView
            {
            }
            """;

        var text = GeneratorHarness.Generate(source, new RegistrationGenerator());

        Assert.Contains(
          "DynamicDependency(global::System.Diagnostics.CodeAnalysis.DynamicallyAccessedMemberTypes.PublicConstructors, typeof(global::Sample.ScreenView))",
          text,
          StringComparison.Ordinal);
    }

    [Fact]
    public void Registration_WritesTheViewTable()
    {
        const string source = """
            namespace Sample;

            [Keel.Attributes.View(typeof(Sample.ScreenView))]
            public sealed class Screen : Keel.ViewModels.ViewModel
            {
            }

            public sealed class ScreenView
            {
            }
            """;

        var text = GeneratorHarness.Generate(source, new RegistrationGenerator());

        Assert.Contains("global::Keel.Abstractions.Views.IViewTable", text, StringComparison.Ordinal);
        Assert.Contains("internal sealed class KeelViews", text, StringComparison.Ordinal);
        Assert.Contains("if (viewModelType == typeof(global::Sample.Screen))", text, StringComparison.Ordinal);
        Assert.Contains("viewType = typeof(global::Sample.ScreenView);", text, StringComparison.Ordinal);
        Assert.Contains("AddSingleton<", text, StringComparison.Ordinal);
        Assert.Contains("KeelViews>(services);", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Registration_WritesTheKeyedViewTable()
    {
        const string source = """
            namespace Sample;

            [Keel.Attributes.View(typeof(Sample.ScreenView), Key = "first")]
            public sealed class Screen : Keel.ViewModels.ViewModel
            {
            }

            public sealed class ScreenView
            {
            }
            """;

        var text = GeneratorHarness.Generate(source, new RegistrationGenerator());

        Assert.Contains("global::Keel.Abstractions.Views.IKeyedViewTable", text, StringComparison.Ordinal);
        Assert.Contains("internal sealed class KeelKeyedViews", text, StringComparison.Ordinal);
        Assert.Contains("case \"first\":", text, StringComparison.Ordinal);
        Assert.Contains("viewModelType = typeof(global::Sample.Screen);", text, StringComparison.Ordinal);
        Assert.Contains("viewType = typeof(global::Sample.ScreenView);", text, StringComparison.Ordinal);
        Assert.Contains("KeelKeyedViews>(services);", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Registration_ReportsARepeatedViewKey()
    {
        const string source = """
            namespace Sample;

            [Keel.Attributes.View(typeof(Sample.ScreenView), Key = "first")]
            public sealed class Screen : Keel.ViewModels.ViewModel
            {
            }

            [Keel.Attributes.View(typeof(Sample.OtherView), Key = "first")]
            public sealed class Other : Keel.ViewModels.ViewModel
            {
            }

            public sealed class ScreenView
            {
            }

            public sealed class OtherView
            {
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new RegistrationGenerator());
        var diagnostic = Assert.Single(diagnostics, candidate => candidate.Id == "KEEL064");

        Assert.Contains("first", GeneratorHarness.Message(diagnostic), StringComparison.Ordinal);
    }

    [Fact]
    public void Registration_WritesTheModuleTable()
    {
        const string source = """
            namespace Sample;

            [Keel.Attributes.KeelModule("Orders")]
            public sealed class OrdersModule : Keel.Abstractions.Modules.IKeelModule
            {
                public void Configure(Keel.Abstractions.Modules.IKeelModuleBuilder builder)
                {
                }
            }
            """;

        var text = GeneratorHarness.Generate(source, new RegistrationGenerator());

        Assert.Contains("global::Keel.Abstractions.Modules.IKeelModuleTable", text, StringComparison.Ordinal);
        Assert.Contains("internal sealed class KeelModules", text, StringComparison.Ordinal);
        Assert.Contains("case \"Orders\":", text, StringComparison.Ordinal);
        Assert.Contains("moduleType = typeof(global::Sample.OrdersModule);", text, StringComparison.Ordinal);
        Assert.Contains("KeelModules>(services);", text, StringComparison.Ordinal);
        Assert.Contains("AddOrdersModule", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Registration_AssemblyModuleWithoutAClassCompiles()
    {
        const string source = """
            [assembly: Keel.Attributes.KeelModule("Orders")]

            namespace Sample;

            public sealed class OrdersScreen : Keel.ViewModels.ViewModel;
            """;

        var diagnostics = GeneratorHarness.Compile(source, new RegistrationGenerator());

        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error);
    }

    [Fact]
    public void Registration_AssemblyModuleExtensionCompiles()
    {
        const string source = """
            [assembly: Keel.Attributes.KeelModule("Orders")]

            namespace Sample;

            [Keel.Attributes.KeelModule("Orders")]
            public sealed class OrdersModule : Keel.Abstractions.Modules.IKeelModule
            {
                public void Configure(Keel.Abstractions.Modules.IKeelModuleBuilder builder)
                {
                }
            }
            """;

        var diagnostics = GeneratorHarness.Compile(source, new RegistrationGenerator());

        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error);
    }

    [Fact]
    public void Registration_WritesAnAssemblyModuleExtension()
    {
        const string source = """
            [assembly: Keel.Attributes.KeelModule("Orders")]

            namespace Sample;

            [Keel.Attributes.KeelModule("Orders")]
            public sealed class OrdersModule : Keel.Abstractions.Modules.IKeelModule
            {
                public void Configure(Keel.Abstractions.Modules.IKeelModuleBuilder builder)
                {
                }
            }
            """;

        var text = GeneratorHarness.Generate(source, new RegistrationGenerator());

        Assert.Contains("namespace Keel.Generated.Orders", text, StringComparison.Ordinal);
        Assert.Contains("public static class OrdersModuleExtensions", text, StringComparison.Ordinal);
        Assert.Contains("AddOrdersModule(", text, StringComparison.Ordinal);
        Assert.Contains("AddKeelModule<global::Sample.OrdersModule>", text, StringComparison.Ordinal);
        Assert.Contains("internal sealed class ModuleMarker", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Registration_AssemblyModuleWithoutAClassOnlyRegistersTheRegistration()
    {
        const string source = """
            [assembly: Keel.Attributes.KeelModule("Orders")]

            namespace Sample;

            public sealed class OrdersScreen : Keel.ViewModels.ViewModel;
            """;

        var text = GeneratorHarness.Generate(source, new RegistrationGenerator());

        Assert.Contains("namespace Keel.Generated.Orders", text, StringComparison.Ordinal);
        Assert.Contains("ServiceCollectionExtensions.AddKeel(", text, StringComparison.Ordinal);
        Assert.DoesNotContain("AddKeelModule<", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Registration_GeneratedModuleExtensionCompiles()
    {
        const string source = """
            namespace Sample;

            [Keel.Attributes.KeelModule("Orders")]
            public sealed class OrdersModule : Keel.Abstractions.Modules.IKeelModule
            {
                public void Configure(Keel.Abstractions.Modules.IKeelModuleBuilder builder)
                {
                }
            }
            """;

        var diagnostics = GeneratorHarness.Compile(source, new RegistrationGenerator());

        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error);
    }

    [Fact]
    public void Registration_ReportsADuplicateModuleName()
    {
        const string source = """
            namespace Sample;

            [Keel.Attributes.KeelModule("Orders")]
            public sealed class FirstModule : Keel.Abstractions.Modules.IKeelModule
            {
                public void Configure(Keel.Abstractions.Modules.IKeelModuleBuilder builder)
                {
                }
            }

            [Keel.Attributes.KeelModule("Orders")]
            public sealed class SecondModule : Keel.Abstractions.Modules.IKeelModule
            {
                public void Configure(Keel.Abstractions.Modules.IKeelModuleBuilder builder)
                {
                }
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new RegistrationGenerator());

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "KEEL072");
    }

    [Fact]
    public void Registration_ReportsAMissingModuleDependency()
    {
        const string source = """
            namespace Sample;

            [Keel.Attributes.KeelModule("Orders", DependsOn = new[] { "Core" })]
            public sealed class OrdersModule : Keel.Abstractions.Modules.IKeelModule
            {
                public void Configure(Keel.Abstractions.Modules.IKeelModuleBuilder builder)
                {
                }
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new RegistrationGenerator());

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "KEEL071");
    }

    [Fact]
    public void Registration_ReportsATypeWithKeelModuleThatIsNotAModule()
    {
        const string source = """
            namespace Sample;

            [Keel.Attributes.KeelModule("Orders")]
            public sealed class OrdersModule
            {
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new RegistrationGenerator());

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "KEEL073");
    }

    [Fact]
    public void Registration_ReportsAModuleWithConstructorParameters()
    {
        const string source = """
            namespace Sample;

            [Keel.Attributes.KeelModule("Orders")]
            public sealed class OrdersModule : Keel.Abstractions.Modules.IKeelModule
            {
                public OrdersModule(IService service)
                {
                }

                public void Configure(Keel.Abstractions.Modules.IKeelModuleBuilder builder)
                {
                }
            }

            public interface IService;
            """;

        var diagnostics = GeneratorHarness.Run(source, new RegistrationGenerator());

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "KEEL074");
    }

    [Fact]
    public void Registration_WritesModulesInDependencyOrder()
    {
        const string source = """
            namespace Sample;

            [Keel.Attributes.KeelModule("Core")]
            public sealed class CoreModule : Keel.Abstractions.Modules.IKeelModule
            {
                public void Configure(Keel.Abstractions.Modules.IKeelModuleBuilder builder)
                {
                }
            }

            [Keel.Attributes.KeelModule("Orders", DependsOn = new[] { "Core" })]
            public sealed class OrdersModule : Keel.Abstractions.Modules.IKeelModule
            {
                public void Configure(Keel.Abstractions.Modules.IKeelModuleBuilder builder)
                {
                }
            }
            """;

        var generated = GeneratorHarness.Generate(source, new RegistrationGenerator());

        Assert.True(
          generated.IndexOf("case \"Core\":", StringComparison.Ordinal)
          < generated.IndexOf("case \"Orders\":", StringComparison.Ordinal));
    }

    [Fact]
    public void Registration_ReportsAModuleDependencyCycle()
    {
        const string source = """
            namespace Sample;

            [Keel.Attributes.KeelModule("Orders", DependsOn = new[] { "Billing" })]
            public sealed class OrdersModule : Keel.Abstractions.Modules.IKeelModule
            {
                public void Configure(Keel.Abstractions.Modules.IKeelModuleBuilder builder)
                {
                }
            }

            [Keel.Attributes.KeelModule("Billing", DependsOn = new[] { "Orders" })]
            public sealed class BillingModule : Keel.Abstractions.Modules.IKeelModule
            {
                public void Configure(Keel.Abstractions.Modules.IKeelModuleBuilder builder)
                {
                }
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new RegistrationGenerator());

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "KEEL070");
    }

    [Fact]
    public void Registration_KeyedTableCompiles()
    {
        const string source = """
            namespace Sample;

            [Keel.Attributes.View(typeof(Sample.ScreenView), Key = "first")]
            public sealed class Screen : Keel.ViewModels.ViewModel
            {
            }

            public sealed class ScreenView
            {
            }
            """;

        var diagnostics = GeneratorHarness.Compile(source, new RegistrationGenerator());

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void Registration_WritesNamePairsFromAttributeAndConvention()
    {
        const string source = """
            namespace Sample;

            [Keel.Attributes.View(typeof(ScreenView))]
            public sealed class Screen : Keel.ViewModels.ViewModel
            {
            }

            public sealed class ScreenView
            {
            }

            public sealed class OrdersViewModel : Keel.ViewModels.ViewModel
            {
            }

            public sealed class OrdersView
            {
            }
            """;

        var text = GeneratorHarness.Generate(source, new RegistrationGenerator());

        Assert.Contains("internal sealed class KeelNames", text, StringComparison.Ordinal);
        Assert.Contains("\"Sample.Screen\"", text, StringComparison.Ordinal);
        Assert.Contains("\"Screen\"", text, StringComparison.Ordinal);
        Assert.Contains("\"Sample.OrdersViewModel\"", text, StringComparison.Ordinal);
        Assert.Contains("typeof(global::Sample.OrdersView)", text, StringComparison.Ordinal);
    }

    [Fact]
    public void Registration_GeneratesCodeThatCompiles()
    {
        var diagnostics = GeneratorHarness.Compile(Source, new RegistrationGenerator());

        Assert.Empty(diagnostics);
    }
}
