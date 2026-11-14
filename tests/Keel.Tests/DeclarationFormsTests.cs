using Keel.Commands;
using Keel.Models;

namespace Keel.Tests;

/// <summary>
/// Both declaration forms — a field and a partial property — keep working side by side, with hooks, dependent
/// notifications, initializers, parameterized commands, cancellation and the typed command interfaces.
/// </summary>
public class DeclarationFormsTests
{
    [Fact]
    public void FieldForm_KeepsTheInitializer()
    {
        var viewModel = new DeclarationFormsViewModel();

        Assert.Equal(5, viewModel.Count);
    }

    [Fact]
    public void Hooks_RunAroundTheChange_AndOnlyWhenTheValueDiffers()
    {
        var viewModel = new DeclarationFormsViewModel();

        viewModel.Name = "a";
        viewModel.Name = "a";
        viewModel.Name = "b";

        Assert.Equal(["changing:a", "changed:a", "changing:b", "changed:b"], viewModel.Hooks);
    }

    [Fact]
    public void Notifies_RaisesTheDependentProperty()
    {
        var viewModel = new DeclarationFormsViewModel();
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        viewModel.Count = 7;

        Assert.Contains(nameof(DeclarationFormsViewModel.Count), raised);
        Assert.Contains(nameof(DeclarationFormsViewModel.Doubled), raised);
        Assert.Equal(14, viewModel.Doubled);
    }

    [Fact]
    public void Notifies_RefreshesTheCommand()
    {
        var viewModel = new DeclarationFormsViewModel();
        var raised = 0;
        viewModel.SaveCommand.CanExecuteChanged += (_, _) => raised++;

        Assert.False(viewModel.SaveCommand.CanExecute(null));

        viewModel.Name = "filled";

        Assert.Equal(1, raised);
        Assert.True(viewModel.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void RelayCommandT_TakesAParameterAndUsesTypedCanExecute()
    {
        var viewModel = new DeclarationFormsViewModel();

        var command = Assert.IsAssignableFrom<IRelayCommand<int>>(viewModel.RemoveCommand);

        Assert.False(command.CanExecute(0));
        Assert.True(command.CanExecute(3));

        command.Execute(3);
        command.Execute(3);

        Assert.Equal([3, 3], viewModel.Removed);
    }

    [Fact]
    public async Task AsyncCommand_WithArgument_ExposesTheTypedInterface()
    {
        var viewModel = new DeclarationFormsViewModel();
        var command = Assert.IsAssignableFrom<IAsyncRelayCommand<int>>(viewModel.LoadCommand);

        var gate = new TaskCompletionSource();
        viewModel.LoadGate = gate;

        var task = command.ExecuteAsync(42);

        Assert.True(command.IsRunning);
        Assert.False(command.CanExecute(42));

        _ = command.ExecuteAsync(42);
        Assert.Equal(1, viewModel.Loads);

        gate.SetResult();
        await task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.False(command.IsRunning);
    }

    [Fact]
    public async Task AsyncCommand_WithTaskOfResult_Completes()
    {
        var viewModel = new DeclarationFormsViewModel();

        await viewModel.ComputeCommand.ExecuteAsync(null);

        Assert.Equal(1, viewModel.Computes);
        Assert.False(viewModel.ComputeCommand.IsRunning);
    }

    [Fact]
    public async Task AsyncCommand_WithValueTask_Completes()
    {
        var viewModel = new DeclarationFormsViewModel();

        await viewModel.PingCommand.ExecuteAsync(null);

        Assert.Equal(1, viewModel.Pings);
        Assert.IsType<AsyncRelayCommand>(viewModel.PingCommand);
    }

    [Fact]
    public async Task WithCancelCommand_StopsTheRunningExecution()
    {
        var viewModel = new DeclarationFormsViewModel();
        var started = new TaskCompletionSource();
        viewModel.LongStarted = started;

        _ = viewModel.LongCommand.ExecuteAsync(null);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.True(viewModel.LongCommand.IsRunning);
        Assert.True(viewModel.LongCommand.CanBeCanceled);
        Assert.True(viewModel.LongCancelCommand.CanExecute(null));

        viewModel.LongCancelCommand.Execute(null);
        await viewModel.LongCommand.ExecutionTask!.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.False(viewModel.LongCommand.IsRunning);
        Assert.False(viewModel.LongCancelCommand.CanExecute(null));
    }

    [Fact]
    public void BindableBase_UsesTheComparerAndBothCallbacks()
    {
        var model = new CountingModel();
        var changing = new List<string>();
        var changed = new List<string>();

        model.PropertyChanging += (_, args) => changing.Add(args.PropertyName!);
        model.PropertyChanged += (_, args) => changed.Add(args.PropertyName!);

        Assert.True(model.Set("name", "Name"));
        Assert.False(model.Set("NAME", "Name"));
        Assert.True(model.Set("other", "Name"));

        Assert.Equal(["Name", "Name"], changing);
        Assert.Equal(["Name", "Name"], changed);
        Assert.Equal(["name", "other"], model.SeenChanges);
    }

    private sealed class CountingModel : BindableBase
    {
        private string? _name;

        public List<string> SeenChanges { get; } = [];

        public bool Set(string? value, string propertyName)
        {
            return SetProperty(
              ref _name,
              value,
              StringComparer.OrdinalIgnoreCase,
              newValue => SeenChanges.Add(newValue!),
              null,
              propertyName);
        }
    }
}
