using Xunit;

namespace Keel.Generators.Tests;

public class AccessibleNamesGeneratorTests
{
    [Fact]
    public void AnnotatedMembers_BecomeTheAnswerOfTheViewModel()
    {
        var text = GeneratorHarness.Generate(ViewModel, new AccessibleNamesGenerator());

        Assert.Contains("global::Keel.Abstractions.IAccessibleNames", text);
        Assert.Contains("\"Number\" => \"Order number\"", text);
        Assert.Contains("\"Quantity\" => \"How many\"", text);
        Assert.DoesNotContain("Comment", text);
        Assert.Contains("_ => null", text);
    }

    [Fact]
    public void GeneratedNames_Compile()
    {
        Assert.Empty(GeneratorHarness.Compile(ViewModel, new AccessibleNamesGenerator()));
    }

    [Fact]
    public void AnApostropheAndAQuote_AreEscaped()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public partial class OrderViewModel
            {
                [Accessible("The customer's \"number\"")]
                public string? Number { get; set; }
            }
            """;

        var text = GeneratorHarness.Generate(source, new AccessibleNamesGenerator());

        Assert.Contains("The customer's", text);
        Assert.Empty(GeneratorHarness.Compile(source, new AccessibleNamesGenerator()));
    }

    [Fact]
    public void ATypeWithoutPartial_KeepsItsOwnAnswer()
    {
        const string source = """
            using Keel.Attributes;

            namespace Sample;

            public class OrderViewModel
            {
                [Accessible("Order number")]
                public string? Number { get; set; }
            }
            """;

        Assert.Equal(string.Empty, GeneratorHarness.Generate(source, new AccessibleNamesGenerator()));
    }

    [Fact]
    public void ATypeThatAlreadyAnswers_KeepsItsAnswer()
    {
        const string source = """
            using Keel.Abstractions;
            using Keel.Attributes;

            namespace Sample;

            public partial class OrderViewModel : IAccessibleNames
            {
                [Accessible("Order number")]
                public string? Number { get; set; }

                public string? NameFor(string member) => "mine";
            }
            """;

        Assert.Equal(string.Empty, GeneratorHarness.Generate(source, new AccessibleNamesGenerator()));
        Assert.Empty(GeneratorHarness.Compile(source, new AccessibleNamesGenerator()));
    }

    private const string ViewModel = """
        using Keel.Attributes;

        namespace Sample;

        public partial class OrderViewModel
        {
            [Accessible("Order number")]
            public string? Number { get; set; }

            [Accessible("How many")]
            public int Quantity { get; set; }

            public string? Comment { get; set; }
        }
        """;
}
