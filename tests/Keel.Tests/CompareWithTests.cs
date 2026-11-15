using System.ComponentModel.DataAnnotations;
using Keel.Attributes;
using Keel.Models;

namespace Keel.Tests;

/// <summary>
/// <c>[CompareWith]</c>: the error of the confirmation follows its source, the text is an ordinary validation
/// message (plain or from a resource class) and the pair is revalidated when either side changes.
/// </summary>
public partial class CompareWithTests
{
    [Fact]
    public void ReportsAMismatchOnTheDependentMemberOnly()
    {
        var form = new SignUpForm { Name = "ada", Password = "secret", Confirmation = "other" };

        Assert.Contains("Passwords do not match", Messages(form, nameof(SignUpForm.Confirmation)));
        Assert.Empty(Messages(form, nameof(SignUpForm.Password)));
    }

    [Fact]
    public void ClearsTheMismatchWhenTheValuesMatch()
    {
        var form = new SignUpForm { Name = "ada", Password = "secret", Confirmation = "other" };
        List<string?> raised = [];
        form.ErrorsChanged += (_, args) => raised.Add(args.PropertyName);

        form.Confirmation = "secret";

        Assert.Empty(Messages(form, nameof(SignUpForm.Confirmation)));
        Assert.Contains(nameof(SignUpForm.Confirmation), raised);
    }

    [Fact]
    public void RevalidatesThePairWhenTheSourceChanges()
    {
        var form = new SignUpForm { Name = "ada", Password = "secret", Confirmation = "secret" };
        List<string?> raised = [];
        form.ErrorsChanged += (_, args) => raised.Add(args.PropertyName);

        // Confirmation is left alone: the error has to come from a change of Password.
        form.Password = "another";

        Assert.Contains("Passwords do not match", Messages(form, nameof(SignUpForm.Confirmation)));
        Assert.Contains(nameof(SignUpForm.Confirmation), raised);
    }

    [Fact]
    public void WorksForTheWholeModel()
    {
        var form = new SignUpForm { Name = "ada", Password = "secret", Confirmation = "other" };

        form.ValidateAllProperties();

        Assert.True(form.HasErrors);
        Assert.Contains("Passwords do not match", Messages(form, nameof(SignUpForm.Confirmation)));
    }

    [Fact]
    public void Message_ComesFromTheResourceType()
    {
        var form = new LocalizedForm { First = "a", Second = "b" };

        Assert.Contains("Поля не совпадают", Messages(form, nameof(LocalizedForm.Second)));
    }

    [Fact]
    public void WithoutAMessage_NamesBothMembers()
    {
        // The default message comes from the resources, so the culture decides the words.
        using var culture = CultureScope.Use("en");
        var form = new SilentForm { First = "a", Second = "b" };

        Assert.Contains("'Second' must match 'First'.", Messages(form, nameof(SilentForm.Second)));
    }

    private static string[] Messages(ValidatableBase model, string property)
    {
        return model.GetErrors(property).Cast<string>().ToArray();
    }

    /// <summary>
    /// Sign-up form: a required name and a password typed twice.
    /// </summary>
    public partial class SignUpForm : ValidatableBase
    {
        [Observable]
        [Required(ErrorMessage = "Enter a name")]
        public partial string? Name { get; set; }

        [Observable]
        public partial string? Password { get; set; }

        [Observable]
        [CompareWith(nameof(Password), ErrorMessage = "Passwords do not match")]
        public partial string? Confirmation { get; set; }
    }

    /// <summary>
    /// The same pair with the localized message an resx class provides: the IDE completes the name and the
    /// compiler checks it.
    /// </summary>
    public partial class LocalizedForm : ValidatableBase
    {
        [Observable]
        public partial string? First { get; set; }

        [Observable]
        [CompareWith(
          nameof(First),
          ErrorMessageResourceType = typeof(FormResources),
          ErrorMessageResourceName = nameof(FormResources.Mismatch))]
        public partial string? Second { get; set; }
    }

    /// <summary>
    /// A pair without a message: the default names both members, so the error is still readable.
    /// </summary>
    public partial class SilentForm : ValidatableBase
    {
        [Observable]
        public partial string? First { get; set; }

        [Observable]
        [CompareWith(nameof(First))]
        public partial string? Second { get; set; }
    }

    /// <summary>
    /// Stands in for the class a resx file generates: one public static property per key.
    /// </summary>
    public static class FormResources
    {
        public static string Mismatch => "Поля не совпадают";
    }
}
