using System;
using FragmentManager.Commands;

namespace FragmentManager.Tests;

public class RelayCommandTests
{
    [Fact]
    public void Execute_InvokesTheAction()
    {
        var calls = 0;
        var command = new RelayCommand(() => calls++);

        command.Execute(null);

        Assert.Equal(1, calls);
    }

    [Fact]
    public void Execute_WhenCanExecuteIsFalse_DoesNothing()
    {
        var calls = 0;
        var canExecute = false;
        var command = new RelayCommand(() => calls++, () => canExecute);

        command.Execute(null);
        canExecute = true;
        command.Execute(null);

        Assert.Equal(1, calls);
    }

    [Fact]
    public void CanExecuteChanged_IsRaisedOnlyOnRequest()
    {
        var command = new RelayCommand(() => { });
        var raised = 0;
        command.CanExecuteChanged += (_, _) => raised++;

        command.Execute(null);
        Assert.Equal(0, raised);

        command.RaiseCanExecuteChanged();
        Assert.Equal(1, raised);
    }

    [Fact]
    public void GenericCommand_PassesTheParameter()
    {
        var received = 0;
        var command = new RelayCommand<int>(value => received = value);

        command.Execute(21);

        Assert.Equal(21, received);
    }

    [Fact]
    public void GenericCommand_WithWrongParameterType_Throws()
    {
        var command = new RelayCommand<int>(_ => { });

        Assert.Throws<ArgumentException>(() => command.Execute("not an int"));
    }

    [Fact]
    public void GenericCommand_WithNullParameter_ForNullableType_IsAllowed()
    {
        string? received = "initial";
        var command = new RelayCommand<string?>(value => received = value);

        command.Execute(null);

        Assert.Null(received);
    }
}
