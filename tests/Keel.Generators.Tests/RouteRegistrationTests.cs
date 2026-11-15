using Xunit;

namespace Keel.Generators.Tests;

public class RouteRegistrationTests
{
    [Fact]
    public void RoutesOfTheAssembly_BecomeTheTable()
    {
        var text = GeneratorHarness.Generate(Screens, new RegistrationGenerator());

        Assert.Contains("global::Keel.Abstractions.IRouteTable", text);
        Assert.Contains("case \"orders\":", text);
        Assert.Contains("viewModelType = typeof(global::Sample.OrderScreen);", text);
        Assert.Contains("case \"settings/profile\":", text);
        Assert.Contains("AddSingleton<", text);
    }

    [Fact]
    public void TheGeneratedTable_Compiles()
    {
        var diagnostics = GeneratorHarness.Compile(Screens, new RegistrationGenerator());

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void TwoScreensWithOneRoute_AreReported()
    {
        const string source = """
            using Keel.Abstractions;
            using Keel.Attributes;

            namespace Sample;

            [Route("orders")]
            public class OrderScreen : Keel.ViewModels.ViewModel
            {
            }

            [Route("orders")]
            public class InvoiceScreen : Keel.ViewModels.ViewModel
            {
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new RegistrationGenerator());

        var reported = Assert.Single(diagnostics, diagnostic => diagnostic.Id == "KEEL050");
        Assert.Contains("orders", GeneratorHarness.Message(reported));
    }

    [Fact]
    public void ARouteOnAScreenlessType_IsReported()
    {
        const string source = """
            using Keel.Abstractions;
            using Keel.Attributes;

            namespace Sample;

            [Route("orders")]
            public class OrderScreen : Keel.ViewModels.ViewModel
            {
            }

            [Route("helper")]
            public class NotAScreen
            {
            }
            """;

        var diagnostics = GeneratorHarness.Run(source, new RegistrationGenerator());

        var reported = Assert.Single(diagnostics, diagnostic => diagnostic.Id == "KEEL051");
        Assert.Contains("helper", GeneratorHarness.Message(reported));
    }

    private const string Screens = """
        using Keel.Abstractions;
        using Keel.Attributes;

        namespace Sample;

        [Route("orders")]
        public class OrderScreen : Keel.ViewModels.ViewModel
        {
        }

        [Route("settings/profile")]
        public class ProfileScreen : Keel.ViewModels.ViewModel
        {
        }

        public class ScreenWithoutRoute : Keel.ViewModels.ViewModel
        {
        }
        """;
}
