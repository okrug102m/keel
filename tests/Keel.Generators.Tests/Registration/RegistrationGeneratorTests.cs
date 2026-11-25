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
    public void Registration_GeneratesCodeThatCompiles()
    {
        var diagnostics = GeneratorHarness.Compile(Source, new RegistrationGenerator());

        Assert.Empty(diagnostics);
    }
}
