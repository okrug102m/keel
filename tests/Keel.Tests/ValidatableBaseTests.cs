using System.ComponentModel.DataAnnotations;
using Keel.Attributes;
using Keel.Models;

namespace Keel.Tests;

public partial class ValidatableBaseTests
{
    [Fact]
    public void GeneratedSetter_ReportsAViolation()
    {
        var model = new OrderViewModel();

        model.Number = "ab";

        Assert.True(model.HasErrors);
        Assert.Contains(model.GetErrors(nameof(OrderViewModel.Number)).Cast<string>(), message => message.Contains('3'));
    }

    [Fact]
    public void GeneratedSetter_ClearsTheErrorWhenTheValueBecomesValid()
    {
        var model = new OrderViewModel { Number = "ab" };
        var raised = new List<string?>();
        model.ErrorsChanged += (_, args) => raised.Add(args.PropertyName);

        model.Number = "ABC-1";

        Assert.False(model.HasErrors);
        Assert.Equal([nameof(OrderViewModel.Number)], raised);
    }

    [Fact]
    public void ValidateAllProperties_FindsEveryViolation()
    {
        var model = new OrderViewModel();

        model.ValidateAllProperties();

        Assert.True(model.HasErrors);
        Assert.NotEmpty(model.GetErrors(nameof(OrderViewModel.Number)).Cast<string>());
        Assert.NotEmpty(model.GetErrors(nameof(OrderViewModel.Quantity)).Cast<string>());
    }

    [Fact]
    public void ClearErrors_DropsEverything()
    {
        var model = new OrderViewModel { Number = "ab", Quantity = -5 };
        var errors = 0;
        model.ErrorsChanged += (_, _) => errors++;

        model.ClearErrors();

        Assert.False(model.HasErrors);
        Assert.True(errors >= 2);
        Assert.Empty(model.GetErrors(null).Cast<string>());
    }

    public partial class OrderViewModel : ValidatableBase
    {
        [Observable]
        [Required]
        [StringLength(20, MinimumLength = 3)]
        public partial string? Number { get; set; }

        [Observable]
        [Range(1, 100)]
        public partial int Quantity { get; set; }
    }
}
