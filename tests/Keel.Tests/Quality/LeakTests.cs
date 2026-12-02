using System.ComponentModel;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// Objects the framework creates must die when their owner releases them: a static registry, a subscription or
/// an unfinished task that keeps a screen alive is a leak even when the lifecycle hooks look correct.
/// </summary>
[Collection(KeelRuntimeSharedState.Name)]
public class LeakTests
{
    [Fact]
    public void Navigation_ReleasesAThousandScreensAndTheirTasks()
    {
        var references = CreateAndDropNavigation(1_000);

        Collect();

        Assert.All(references, reference => Assert.False(reference.IsAlive));
    }

    [Fact]
    public async Task Dialogs_ReleaseAThousandScreensAndTheirTasks()
    {
        var references = await CreateAndDropDialogs(1_000);

        Collect();

        Assert.All(references, reference => Assert.False(reference.IsAlive));
    }

    [Fact]
    public void Destroy_UnsubscribesFromPropertyChanged()
    {
        var source = new LeakSource();
        var reference = SubscribeAndDestroy(source);

        Collect();

        Assert.False(reference.IsAlive);
        GC.KeepAlive(source);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] CreateAndDropNavigation(int count)
    {
        var services = new ServiceCollection();
        services.AddScoped<LeakRoot>();
        services.AddScoped<LeakScreen>();

        using var provider = services.BuildServiceProvider();
        var navigation = new NavigationService(provider.GetRequiredService<IServiceScopeFactory>(), new ImmediateUiDispatcher());
        var references = new WeakReference[count * 4];

        for (var index = 0; index < count; index++)
        {
            navigation.NavigateTo<LeakRoot>();
            var root = Assert.IsType<LeakRoot>(navigation.Current);

            navigation.NavigateTo<LeakScreen>(saveHistory: true);
            var screen = Assert.IsType<LeakScreen>(navigation.Current);

            references[(index * 4) + 0] = new WeakReference(root);
            references[(index * 4) + 1] = new WeakReference(root.Signal);
            references[(index * 4) + 2] = new WeakReference(screen);
            references[(index * 4) + 3] = new WeakReference(screen.Signal);

            navigation.Back();
        }

        navigation.Dispose();

        return references;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<WeakReference[]> CreateAndDropDialogs(int count)
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var host = new ConfirmingHost();
        var dialogs = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), host);

        for (var index = 0; index < count; index++)
        {
            await dialogs.ShowAsync<LeakDialog, string>().ConfigureAwait(false);
        }

        return [.. host.References];
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference SubscribeAndDestroy(LeakSource source)
    {
        var subscriber = new LeakSubscriber(source);

        subscriber.OnCreated();
        source.Raise();
        subscriber.OnDestroy();

        return new WeakReference(subscriber);
    }

    private static void Collect()
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }

        GC.Collect();
    }
}

public sealed class LeakRoot : ViewModel
{
    public TaskCompletionSource Signal { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}

public sealed class LeakScreen : ViewModel
{
    public TaskCompletionSource Signal { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}

public sealed class LeakDialog : ViewModel, IDialogResultSource<string>, IDialogResultSource
{
    public TaskCompletionSource<string?> Signal { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<string?> Result => Signal.Task;

    Task IDialogResultSource.Result => Result;

    Task<object?> IDialogResultSource.BoxedResult => BoxAsync();

    public void Confirm(string value) => Signal.TrySetResult(value);

    private async Task<object?> BoxAsync() => await Result.ConfigureAwait(false);
}

public sealed class LeakSource : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public void Raise() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));

    public int Value { get; private set; }
}

public sealed class LeakSubscriber : ViewModel
{
    private readonly LeakSource _source;

    public LeakSubscriber(LeakSource source) => _source = source;

    public override void OnCreated() => _source.PropertyChanged += OnSourceChanged;

    public override void OnDestroy()
    {
        _source.PropertyChanged -= OnSourceChanged;
        base.OnDestroy();
    }

    private void OnSourceChanged(object? sender, PropertyChangedEventArgs args)
    {
        _ = sender;
        _ = args;
    }
}

internal sealed class ConfirmingHost : IDialogHost
{
    public List<WeakReference> References { get; } = [];

    public Task ShowAsync(object dialog, CancellationToken cancellationToken)
    {
        _ = cancellationToken;

        var leakDialog = (LeakDialog)dialog;
        References.Add(new WeakReference(leakDialog));
        References.Add(new WeakReference(leakDialog.Signal));
        leakDialog.Confirm("confirmed");

        return Task.CompletedTask;
    }
}
