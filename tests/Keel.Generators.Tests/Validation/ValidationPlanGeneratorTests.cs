using Xunit;

namespace Keel.Generators.Tests;

public class ValidationPlanGeneratorTests
{
    [Fact]
    public void AnnotatedMembers_AreTheOnesOfThePlan()
    {
        var text = GeneratorHarness.Generate(ViewModels, new ValidationPlanGenerator());

        Assert.Contains("new(\"Number\"", text);
        Assert.Contains("new(\"Quantity\"", text);
        Assert.DoesNotContain("Comment", text);
        Assert.Contains("protected override", text);
        Assert.Contains("ValidationMembers", text);
        Assert.Contains("new global::System.ComponentModel.DataAnnotations.RequiredAttribute()", text);
        Assert.Contains("new global::System.ComponentModel.DataAnnotations.RangeAttribute(1, 10)", text);
    }

    [Fact]
    public void GeneratedPlan_Compiles()
    {
        var diagnostics = GeneratorHarness.Compile(ViewModels, new ValidationPlanGenerator());

        Assert.Empty(diagnostics);
    }

    [Fact]
    public void InheritedMembers_ArePartOfThePlan()
    {
        const string source = """
            using System.ComponentModel.DataAnnotations;
            using Keel.Models.Validation;

            namespace Sample;

            public partial class BaseViewModel : ValidatableBase
            {
                [Required]
                public string? Number { get; set; }
            }

            public partial class OrderViewModel : BaseViewModel
            {
                [Range(1, 10)]
                public int Quantity { get; set; }
            }
            """;

        var text = GeneratorHarness.Generate(source, new ValidationPlanGenerator());

        Assert.Contains("new(\"Number\"", text);
        Assert.Contains("new(\"Quantity\"", text);
        Assert.Empty(GeneratorHarness.Compile(source, new ValidationPlanGenerator()));
    }

    [Fact]
    public void TypeWithoutPartial_KeepsTheReflectedPlan()
    {
        const string source = """
            using System.ComponentModel.DataAnnotations;
            using Keel.Models.Validation;

            namespace Sample;

            public class OrderViewModel : ValidatableBase
            {
                [Required]
                public string? Number { get; set; }
            }
            """;

        Assert.Equal(string.Empty, GeneratorHarness.Generate(source, new ValidationPlanGenerator()));
    }

    [Fact]
    public void AnApplicationThatWritesThePlanItself_KeepsIt()
    {
        const string source = """
            using System.Collections.Generic;
            using System.ComponentModel.DataAnnotations;
            using Keel.Models.Validation;

            namespace Sample;

            public partial class OrderViewModel : ValidatableBase
            {
                [Required]
                public string? Number { get; set; }

                protected override IReadOnlyList<ValidationMember> ValidationMembers => [];
            }
            """;

        Assert.Equal(string.Empty, GeneratorHarness.Generate(source, new ValidationPlanGenerator()));
        Assert.Empty(GeneratorHarness.Compile(source, new ValidationPlanGenerator()));
    }

    [Fact]
    public void AnnotatedMembersOfANestedType_ArePartOfItsPlan()
    {
        const string source = """
            using System.ComponentModel.DataAnnotations;
            using Keel.Models.Validation;

            namespace Sample;

            public static partial class Screens
            {
                public partial class OrderViewModel : ValidatableBase
                {
                    [Required]
                    public string? Number { get; set; }
                }
            }
            """;

        var text = GeneratorHarness.Generate(source, new ValidationPlanGenerator());

        Assert.Contains("static partial class Screens", text);
        Assert.Contains("new(\"Number\"", text);
        Assert.Empty(GeneratorHarness.Compile(source, new ValidationPlanGenerator()));
    }

    [Fact]
    public void ATypeInsideANonPartialType_KeepsTheReflectedPlan()
    {
        const string source = """
            using System.ComponentModel.DataAnnotations;
            using Keel.Models.Validation;

            namespace Sample;

            public static class Screens
            {
                public partial class OrderViewModel : ValidatableBase
                {
                    [Required]
                    public string? Number { get; set; }
                }
            }
            """;

        Assert.Equal(string.Empty, GeneratorHarness.Generate(source, new ValidationPlanGenerator()));
    }

    [Fact]
    public void NamedArgumentsOfAnAttribute_AreWrittenToo()
    {
        const string source = """
            using System.ComponentModel.DataAnnotations;
            using Keel.Models.Validation;

            namespace Sample;

            public partial class Form : ValidatableBase
            {
                [StringLength(20, MinimumLength = 3, ErrorMessage = "Too long")]
                public string? Number { get; set; }
            }
            """;

        var text = GeneratorHarness.Generate(source, new ValidationPlanGenerator());

        Assert.Contains("StringLengthAttribute(20)", text);
        Assert.Contains("MinimumLength = 3", text);
        Assert.Contains("ErrorMessage = \"Too long\"", text);
        Assert.Empty(GeneratorHarness.Compile(source, new ValidationPlanGenerator()));
    }

    [Fact]
    public void AnAbstractBase_KeepsItsModifier()
    {
        const string source = """
            using System.ComponentModel.DataAnnotations;
            using Keel.Models.Validation;

            namespace Sample;

            public abstract partial class FormViewModel : ValidatableBase
            {
                [Required]
                public string? Number { get; set; }
            }
            """;

        var text = GeneratorHarness.Generate(source, new ValidationPlanGenerator());

        Assert.Contains("public abstract partial class FormViewModel", text);
        Assert.Empty(GeneratorHarness.Compile(source, new ValidationPlanGenerator()));
    }

    private const string ViewModels = """
        using System.ComponentModel.DataAnnotations;
        using Keel.Models.Validation;

        namespace Sample;

        public partial class OrderViewModel : ValidatableBase
        {
            [Required]
            public string? Number { get; set; }

            [Range(1, 10)]
            public int Quantity { get; set; }

            public string? Comment { get; set; }
        }
        """;
}
