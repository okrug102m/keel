using System.ComponentModel.DataAnnotations;
using Keel.Attributes;
using Keel.Commands;
using Keel.Models;
using Keel.ViewModels;

namespace Keel.Tests;

public class ObservablePropertyGeneratorTests
{
    [Fact]
    public void ObservableProperty_RaisesNotification_FromTheSetter()
    {
        var viewModel = new GeneratedViewModel();
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        viewModel.Progress = 5;

        Assert.Equal(5, viewModel.Progress);
        Assert.Equal([nameof(GeneratedViewModel.Progress)], raised);
    }

    [Fact]
    public void ObservableProperty_WithTheSameValue_DoesNotRaise()
    {
        var viewModel = new GeneratedViewModel();
        var raised = 0;
        viewModel.PropertyChanged += (_, _) => raised++;

        viewModel.Name = "a";
        viewModel.Name = "a";

        Assert.Equal(1, raised);
    }

    [Fact]
    public void RelayCommand_IsCreatedOnce_AndRunsTheMethod()
    {
        var viewModel = new GeneratedViewModel();

        viewModel.IncrementCommand.Execute(null);
        viewModel.IncrementCommand.Execute(null);

        Assert.Equal(2, viewModel.Calls);
        Assert.Same(viewModel.IncrementCommand, viewModel.IncrementCommand);
        Assert.IsType<RelayCommand>(viewModel.IncrementCommand);
    }

    [Fact]
    public void RelayCommand_UsesTheCanExecuteMember()
    {
        var viewModel = new GeneratedViewModel();

        Assert.False(viewModel.GuardedCommand.CanExecute(null));

        viewModel.Allow = true;
        Assert.True(viewModel.GuardedCommand.CanExecute(null));
    }

    [Fact]
    public void RelayCommand_ForAsyncMethod_ReturnsAnAsyncCommand()
    {
        var viewModel = new GeneratedViewModel();

        Assert.IsType<AsyncRelayCommand>(viewModel.RunCommand);
    }

    [Fact]
    public void SealedType_StillRaisesNotification()
    {
        var viewModel = new SealedViewModel();
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        viewModel.Count = 3;

        Assert.Equal(3, viewModel.Count);
        Assert.Equal([nameof(SealedViewModel.Count)], raised);
    }

    [Fact]
    public void SealedValidatableType_StillReportsViolations()
    {
        var model = new SealedValidatableViewModel();

        model.Amount = 50;

        Assert.True(model.HasErrors);
    }
}

public partial class GeneratedViewModel : ViewModel
{
    [Observable]
    public partial double Progress { get; set; }

    [Observable]
    public partial string? Name { get; set; }

    public int Calls { get; private set; }

    public bool Allow { get; set; }

    [RelayCommand]
    private void Increment() => Calls++;

    [RelayCommand(CanExecute = nameof(Allow))]
    private void Guarded() => Calls++;

    [RelayCommand]
    private Task RunAsync()
    {
        Calls++;
        return Task.CompletedTask;
    }
}

// A sealed type can never match the IValidatable pattern, so the generator must not write it.
public sealed partial class SealedViewModel : ViewModel
{
    [Observable]
    public partial int Count { get; set; }
}

// A sealed type that does implement IValidatable keeps the validation call.
public sealed partial class SealedValidatableViewModel : ValidatableBase
{
    [Observable]
    [Range(1, 10)]
    public partial int Amount { get; set; }
}
