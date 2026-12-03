using Xunit;

namespace Keel.Generators.Tests.Registration;

public class ModuleKeyAnalyzerTests
{
    [Fact]
    public void Analyzer_ReportsAMissingModuleKey()
    {
        const string source = """
            namespace Sample;

            public sealed class OrdersModule : Keel.Abstractions.Modules.IKeelModule
            {
                public void Configure(Keel.Abstractions.Modules.IKeelModuleBuilder builder)
                {
                    builder.Screen("missing");
                }
            }
            """;

        var diagnostics = GeneratorHarness.Analyze(source, new ModuleKeyAnalyzer());

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "KEEL063");
    }

    [Fact]
    public void Analyzer_ReportsAKeyOfTheWrongRole()
    {
        const string source = """
            namespace Sample;

            public sealed class OrdersModule : Keel.Abstractions.Modules.IKeelModule
            {
                public void Configure(Keel.Abstractions.Modules.IKeelModuleBuilder builder)
                {
                    builder.Fragment("screen-key");
                }
            }

            [Keel.Attributes.View(typeof(ScreenView), Key = "screen-key")]
            public sealed class ScreenModel : Keel.ViewModels.ViewModel;

            public sealed class ScreenView;
            """;

        var diagnostics = GeneratorHarness.Analyze(source, new ModuleKeyAnalyzer());

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "KEEL066");
    }

    [Fact]
    public void Analyzer_AcceptsAnExistingKeyOfTheRightRole()
    {
        const string source = """
            namespace Sample;

            public sealed class OrdersModule : Keel.Abstractions.Modules.IKeelModule
            {
                public void Configure(Keel.Abstractions.Modules.IKeelModuleBuilder builder)
                {
                    builder.Screen("screen-key");
                }
            }

            [Keel.Attributes.View(typeof(ScreenView), Key = "screen-key")]
            public sealed class ScreenModel : Keel.ViewModels.ViewModel;

            public sealed class ScreenView;
            """;

        var diagnostics = GeneratorHarness.Analyze(source, new ModuleKeyAnalyzer());

        Assert.DoesNotContain(diagnostics, diagnostic => diagnostic.Id is "KEEL063" or "KEEL066");
    }
}
