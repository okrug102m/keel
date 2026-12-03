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
    public void Registration_GeneratesCodeThatCompiles()
    {
        var diagnostics = GeneratorHarness.Compile(Source, new RegistrationGenerator());

        Assert.Empty(diagnostics);
    }
}
