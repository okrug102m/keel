using Keel.Attributes;
using Keel.ViewModels;

namespace Keel.Tests;

public partial class ParityViewModel : ViewModel
{
    [Observable]
    [NotifyPropertyChangedFor(nameof(Doubled))]
    private int _count = 5;

    public List<string> Hooks { get; } = [];

    public int Loads { get; private set; }

    public int Computes { get; private set; }

    public int Pings { get; private set; }

    public List<int> Removed { get; } = [];

    public TaskCompletionSource? LongStarted { get; set; }

    public TaskCompletionSource? LoadGate { get; set; }

    [Observable]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string? Name { get; set; }

    public int Doubled => Count * 2;

    public int Saves { get; private set; }

    private bool CanSave => Name != null;

    [RelayCommand(CanExecute = nameof(CanSave))]
    public void Save() => Saves++;

    private bool CanRemove(int item) => item > 0 && Removed.Count < 100;

    [RelayCommand(CanExecute = nameof(CanRemove))]
    public void Remove(int item) => Removed.Add(item);

    [RelayCommand]
    public async Task LoadAsync(int id, CancellationToken cancellationToken)
    {
        Loads++;

        if (LoadGate != null)
        {
            await LoadGate.Task.WaitAsync(cancellationToken);
        }
    }

    [RelayCommand]
    public async Task<int> ComputeAsync()
    {
        Computes++;
        await Task.Yield();
        return 42;
    }

    [RelayCommand]
    public ValueTask PingAsync()
    {
        Pings++;
        return ValueTask.CompletedTask;
    }

    [RelayCommand(IncludeCancelCommand = true)]
    public async Task LongAsync(CancellationToken cancellationToken)
    {
        LongStarted?.TrySetResult();
        await Task.Delay(Timeout.Infinite, cancellationToken);
    }

    partial void OnNameChanging(string? value) => Hooks.Add($"changing:{value}");

    partial void OnNameChanged(string? value) => Hooks.Add($"changed:{value}");
}
