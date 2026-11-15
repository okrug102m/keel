using Keel.Attributes;
using Keel.Models;

namespace Keel.Tests;

/// <summary>
/// The fallback validation text comes from the resources: English is the neutral file, Russian is a satellite
/// assembly next to <c>Keel.dll</c>. An application that configures its own message keeps it in every culture.
/// </summary>
public partial class ValidationResourcesTests
{
    [Fact]
    public void Fallback_IsEnglishByDefault()
    {
        using var culture = CultureScope.Use("en");
        var form = new PairForm { First = "a", Second = "b" };

        Assert.Contains("'Second' must match 'First'.", Messages(form, nameof(PairForm.Second)));
    }

    [Fact]
    public void Fallback_FollowsTheSatelliteAssembly()
    {
        using var culture = CultureScope.Use("ru");
        var form = new PairForm { First = "a", Second = "b" };

        Assert.Contains(
          "Значение «Second» должно совпадать со значением «First».",
          Messages(form, nameof(PairForm.Second)));
    }

    [Fact]
    public void ConfiguredMessage_WinsOverTheResource()
    {
        using var culture = CultureScope.Use("ru");
        var form = new WithOwnMessageForm { First = "a", Second = "b" };

        Assert.Contains("Поля не совпадают", Messages(form, nameof(WithOwnMessageForm.Second)));
    }

    /// <summary>A pair without a message: both members are named by the resource.</summary>
    public partial class PairForm : ValidatableBase
    {
        [Observable]
        public partial string? First { get; set; }

        [Observable]
        [CompareWith(nameof(First))]
        public partial string? Second { get; set; }
    }

    /// <summary>A pair with a message of the application: the resources stay out of it.</summary>
    public partial class WithOwnMessageForm : ValidatableBase
    {
        [Observable]
        public partial string? First { get; set; }

        [Observable]
        [CompareWith(nameof(First), ErrorMessage = "Поля не совпадают")]
        public partial string? Second { get; set; }
    }

    private static string[] Messages(ValidatableBase model, string property) =>
      [.. model.GetErrors(property).Cast<string>()];
}
