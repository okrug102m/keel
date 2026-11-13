using System.ComponentModel.DataAnnotations;
using Keel.Attributes;
using Keel.Models;

namespace Keel.Tests;

public class RequiresValidCommandTests
{
    [Fact]
    public void Command_IsDisabledWhileTheModelHasErrors()
    {
        var viewModel = new ValidatedCommandViewModel { Name = "ab" };

        Assert.True(viewModel.HasErrors);
        Assert.False(viewModel.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void Command_IsEnabledWhenTheModelIsValid()
    {
        var viewModel = new ValidatedCommandViewModel { Name = "order" };

        Assert.False(viewModel.HasErrors);
        Assert.True(viewModel.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void Command_RaisesCanExecuteChangedWhenValidationChanges()
    {
        var viewModel = new ValidatedCommandViewModel { Name = "ab" };
        var raised = 0;
        viewModel.SaveCommand.CanExecuteChanged += (_, _) => raised++;

        viewModel.Name = "order";

        Assert.True(raised > 0);
    }

    [Fact]
    public void Command_CombinesValidityWithItsOwnPredicate()
    {
        var viewModel = new ValidatedCommandViewModel { Name = "order" };

        Assert.True(viewModel.GuardedCommand.CanExecute(null));

        viewModel.AllowGuarded = false;

        Assert.False(viewModel.GuardedCommand.CanExecute(null));

        viewModel.AllowGuarded = true;
        viewModel.Name = "ab";

        Assert.False(viewModel.GuardedCommand.CanExecute(null));
    }

    [Fact]
    public void CommandWithAParameter_FollowsValidation()
    {
        var viewModel = new ValidatedCommandViewModel { Name = "ab" };

        Assert.False(viewModel.PickCommand.CanExecute("x"));

        viewModel.Name = "order";

        Assert.True(viewModel.PickCommand.CanExecute("x"));
    }
}

public sealed partial class ValidatedCommandViewModel : ValidatableBase
{
    public int Saved { get; private set; }

    public string? Picked { get; private set; }

    public bool AllowGuarded { get; set; } = true;

    [Observable]
    [Required]
    [StringLength(10, MinimumLength = 3)]
    public partial string? Name { get; set; }

    [Command(RequiresValid = true)]
    private void Save() => Saved++;

    [Command(CanExecute = nameof(AllowGuarded), RequiresValid = true)]
    private void Guarded() => Saved++;

    [Command(RequiresValid = true)]
    private void Pick(string code) => Picked = code;
}
