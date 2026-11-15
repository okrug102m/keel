using System.ComponentModel.DataAnnotations;
using System.Reflection;
using Keel.Models;

namespace Keel.Tests;

public partial class ValidationPlanTests
{
    [Fact]
    public void ValidateAllProperties_ReadsThePlanOfTheGenerator()
    {
        var model = new Form();

        model.ValidateAllProperties();

        Assert.True(model.HasErrors);
        Assert.NotEmpty(model.GetErrors(nameof(Form.Number)).Cast<string>());
        Assert.NotNull(PlanField());
    }

    [Fact]
    public void AValueThatPasses_LeavesNoError()
    {
        var model = new Form { Number = "420", Comment = "an unannotated member" };

        model.ValidateAllProperties();

        Assert.False(model.HasErrors);
    }

    [Fact]
    public void ThePlan_NamesOnlyTheAnnotatedMembers()
    {
        var model = new Form();

        model.ValidateAllProperties();

        Assert.Empty(model.GetErrors(nameof(Form.Comment)).Cast<string>());
    }

    [Fact]
    public void TheSetterJudgesTheValue_WithTheRulesOfThePlan()
    {
        var model = new Form();

        model.Number = "";
        var required = Messages(model, nameof(Form.Number));

        model.Number = "ab";
        var tooShort = Messages(model, nameof(Form.Number));

        model.Number = "abc";
        var valid = Messages(model, nameof(Form.Number));

        Assert.NotEmpty(required);
        Assert.Equal(["Too long"], tooShort);
        Assert.Empty(valid);
    }

    [Fact]
    public void AMemberWithoutRules_IsNotJudged()
    {
        var model = new Form { Number = "420" };

        model.Comment = "";
        model.ValidateProperty("anything", nameof(Form.Comment));

        Assert.Empty(Messages(model, nameof(Form.Comment)));
        Assert.False(model.HasErrors);
    }

    [Fact]
    public void TheGeneratedPlan_AndTheReflectedOne_JudgeTheSame()
    {
        var generated = new Form();
        var reflected = new ReflectedForm();

        string?[] values = [null, "", "ab", "a valid value that is far too long"];

        foreach (var value in values)
        {
            generated.Number = value;
            reflected.Number = value;

            Assert.Equal(
              Messages(reflected, nameof(ReflectedForm.Number)),
              Messages(generated, nameof(Form.Number)));
        }
    }

    private static string[] Messages(ValidatableBase model, string member) =>
      [.. model.GetErrors(member).Cast<string>()];

    private static FieldInfo? PlanField() =>
      typeof(Form).GetField("_validationMembers", BindingFlags.NonPublic | BindingFlags.Static);

    public partial class Form : ValidatableBase
    {
        private string? _number;
        private string? _comment;

        [Required]
        [StringLength(20, MinimumLength = 3, ErrorMessage = "Too long")]
        public string? Number
        {
            get => _number;
            set
            {
                if (SetProperty(ref _number, value))
                {
                    ValidateProperty(value, nameof(Number));
                }
            }
        }

        public string? Comment
        {
            get => _comment;
            set => SetProperty(ref _comment, value);
        }
    }

    /// <summary>
    /// Same members, declared without <c>partial</c>: no plan is generated, so the base class reflects.
    /// </summary>
    private sealed class ReflectedForm : ValidatableBase
    {
        private string? _number;

        [Required]
        [StringLength(20, MinimumLength = 3, ErrorMessage = "Too long")]
        public string? Number
        {
            get => _number;
            set
            {
                if (SetProperty(ref _number, value))
                {
                    ValidateProperty(value, nameof(Number));
                }
            }
        }
    }
}
