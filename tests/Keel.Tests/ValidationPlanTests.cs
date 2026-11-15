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
        var model = new Form { Number = "42", Comment = "an unannotated member" };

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

    private static FieldInfo? PlanField() =>
      typeof(Form).GetField("_validationMembers", BindingFlags.NonPublic | BindingFlags.Static);

    public partial class Form : ValidatableBase
    {
        [Required]
        public string? Number { get; set; }

        public string? Comment { get; set; }
    }
}
