using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// The cancellation and result paths of <see cref="DialogService"/>: a dialog that answers while its host is
/// still open must keep the answer, a caller cancellation is a null result rather than an exception, a foreign
/// cancellation still propagates, and the host is awaited even after the result is known. The general lifetime
/// order is covered elsewhere; these tests pin the branches a mutation can flip without touching it.
/// </summary>
public class DialogServiceMutationTests
{
    [Fact]
    public void Constructor_RejectsANullScopeFactory()
    {
        Assert.Throws<ArgumentNullException>(() =>
          new DialogService(null!, new ImmediateHost(), NoDialogs.Instance, TypeFactory.Instance));
    }

    [Fact]
    public void Constructor_RejectsANullHost()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();

        Assert.Throws<ArgumentNullException>(() =>
          new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), null!, NoDialogs.Instance, TypeFactory.Instance));
    }

    [Fact]
    public void Constructor_RejectsANullDialogTable()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();

        Assert.Throws<ArgumentNullException>(() =>
          new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), new ImmediateHost(), null!, TypeFactory.Instance));
    }

    [Fact]
    public void Constructor_RejectsANullTypeFactory()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();

        Assert.Throws<ArgumentNullException>(() =>
          new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), new ImmediateHost(), NoDialogs.Instance, null!));
    }

    [Fact]
    public async Task ShowAsync_ByType_RejectsANullType()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), new ImmediateHost());

        await Assert.ThrowsAsync<ArgumentNullException>(() => service.ShowAsync((Type)null!));
    }

    [Fact]
    public async Task ShowAsync_ByRoute_RejectsAnEmptyRoute()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), new ImmediateHost());

        await Assert.ThrowsAsync<ArgumentNullException>(() => service.ShowAsync((string)null!));
        await Assert.ThrowsAsync<ArgumentException>(() => service.ShowAsync(string.Empty));
        await Assert.ThrowsAsync<ArgumentException>(() => service.ShowAsync("   "));
    }

    [Fact]
    public async Task ShowAsync_WithAnAlreadyCancelledToken_ThrowsBeforeResolvingAnything()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var host = new ImmediateHost();
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), host);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
          service.ShowAsync<ProbeDialog, string>(new CancellationToken(canceled: true)));

        // The dialog must not even be shown: cancellation is checked before the scope is created.
        Assert.Null(host.Dialog);
    }

    [Fact]
    public async Task Dialog_ThatAnswersWhileTheHostIsOpen_KeepsItsAnswer()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var host = new GatedHost();
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), host);

        var show = service.ShowAsync<ProbeDialog, string>();
        var dialog = Assert.IsType<ProbeDialog>(await host.Shown.Task.WaitAsync(TimeSpan.FromSeconds(5)));

        // The answer arrives before the window closes: it must win over the host completing first.
        dialog.Confirm("answer");
        host.Release();

        var result = await show.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal("answer", result);
    }

    [Fact]
    public async Task CallerCancellation_ReturnsNull_InsteadOfThrowing()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var host = new GatedHost(cancelWithCallerToken: true);
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), host);
        using var cancellation = new CancellationTokenSource();

        var show = service.ShowAsync<ProbeDialog, string>(cancellation.Token);
        _ = await host.Shown.Task.WaitAsync(TimeSpan.FromSeconds(5));

        // The host observes the same token as a real window does: the caller cancelling closes the dialog.
        cancellation.Cancel();

        var result = await show.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Null(result);
    }

    [Fact]
    public async Task CallerCancellation_CompletesTheResultTask_OfTheDialog()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var host = new GatedHost(cancelWithCallerToken: true);
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), host);
        using var cancellation = new CancellationTokenSource();

        var show = service.ShowAsync<ProbeDialog, string>(cancellation.Token);
        var dialog = Assert.IsType<ProbeDialog>(await host.Shown.Task.WaitAsync(TimeSpan.FromSeconds(5)));

        cancellation.Cancel();

        _ = await show.WaitAsync(TimeSpan.FromSeconds(5));

        // Complete runs on the cancellation path too: nothing may wait on the answer of a closed dialog.
        Assert.True(dialog.Result.IsCompleted);
        Assert.Null(await dialog.Result);
    }

    [Fact]
    public async Task ForeignCancellation_OfTheHost_Propagates()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var host = new ForeignCancellingHost();
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), host);

        // The caller did not cancel: a host that cancelled for its own reason is not a null result.
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
          service.ShowAsync<ProbeDialog, string>().WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task HostFailure_Propagates_AndTheDialogIsStillDestroyed()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var host = new FailingHost();
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), host);

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() =>
          service.ShowAsync<ProbeDialog, string>());

        Assert.Same(host.Failure, failure);
        var dialog = Assert.IsType<ProbeDialog>(host.Dialog);
        Assert.Equal(1, dialog.Destroyed);
    }

    [Fact]
    public async Task ShowAsync_WaitsForTheHost_EvenAfterTheResultIsKnown()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var host = new GatedHost(confirmImmediately: true);
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), host);

        var show = service.ShowAsync<ProbeDialog, string>();

        // The dialog answered at once, but the window is still closing: the caller must not finish early.
        Assert.True(await host.Shown.Task.WaitAsync(TimeSpan.FromSeconds(5)) is not null);
        await Task.Delay(100);
        Assert.False(show.IsCompleted, "ShowAsync completed while the host was still open.");

        host.Release();

        Assert.Equal("immediate", await show.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task ShowAsync_ContinuesOnTheCapturedSynchronizationContext()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var host = new GatedHost();
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), host);

        var context = new PumpingSynchronizationContext();
        var previous = SynchronizationContext.Current;
        Task<string?> show;
        SynchronizationContext.SetSynchronizationContext(context);
        try
        {
            show = service.ShowAsync<ContextProbeDialog, string>();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }

        // Let the chain reach the host: the created hooks are synchronous, the wait for the answer is not.
        var dialog = Assert.IsType<ContextProbeDialog>(await host.Shown.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        dialog.Confirm("answer");
        host.Release();

        var drained = 0;
        while (!show.IsCompleted && context.Pending > 0 && drained < 100)
        {
            context.RunOne();
            drained++;
        }

        Assert.True(
          show.IsCompleted,
          "ShowAsync did not finish by draining the captured context: a continuation escaped it.");
        Assert.Equal("answer", await show);
    }

    public sealed class ProbeDialog : DialogViewModel<string>
    {
        public int Destroyed { get; private set; }

        public override void OnDestroy()
        {
            Destroyed++;
            base.OnDestroy();
        }

        public void Confirm(string value) => Close(value);
    }

    /// <summary>
    /// Dialog whose boxed result awaits on the captured context instead of the thread pool: the framework
    /// <see cref="DialogViewModel{TResult}"/> boxes with <c>ConfigureAwait(false)</c> on purpose, and that hop
    /// is invisible in a context-capture probe, so the probe needs a dialog without one.
    /// </summary>
    public sealed class ContextProbeDialog : ViewModel, IDialogResultSource<string>, IDialogResultSource
    {
        private readonly TaskCompletionSource<string?> _result =
          new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<string?> Result => _result.Task;

        Task IDialogResultSource.Result => _result.Task;

        Task<object?> IDialogResultSource.BoxedResult => BoxAsync();

        public void Confirm(string value) => _result.TrySetResult(value);

        private async Task<object?> BoxAsync() => await Result.ConfigureAwait(true);
    }

    /// <summary>Host that completes at once, for the tests that never reach the window logic.</summary>
    private sealed class ImmediateHost : IDialogHost
    {
        public object? Dialog { get; private set; }

        public Task ShowAsync(object dialog, CancellationToken cancellationToken)
        {
            Dialog = dialog;
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Host whose window stays open until the test releases it; it can answer for the dialog at once and can
    /// close itself when the caller's token is cancelled, which is what a real window does.
    /// </summary>
    private sealed class GatedHost : IDialogHost
    {
        private readonly bool _confirmImmediately;
        private readonly bool _cancelWithCallerToken;
        private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public GatedHost(bool confirmImmediately = false, bool cancelWithCallerToken = false)
        {
            _confirmImmediately = confirmImmediately;
            _cancelWithCallerToken = cancelWithCallerToken;
        }

        public TaskCompletionSource<object> Shown { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task ShowAsync(object dialog, CancellationToken cancellationToken)
        {
            Shown.TrySetResult(dialog);

            if (_confirmImmediately)
            {
                ((ProbeDialog)dialog).Confirm("immediate");
            }

            if (_cancelWithCallerToken)
            {
                cancellationToken.Register(() => _gate.TrySetCanceled(cancellationToken));
            }

            return _gate.Task;
        }

        public void Release() => _gate.TrySetResult();
    }

    /// <summary>Host that cancels its show task for a reason of its own, with the caller token untouched.</summary>
    private sealed class ForeignCancellingHost : IDialogHost
    {
        public Task ShowAsync(object dialog, CancellationToken cancellationToken) =>
          Task.FromCanceled(new CancellationToken(canceled: true));
    }

    /// <summary>Host whose window fails: the caller must see the failure, not a null result.</summary>
    private sealed class FailingHost : IDialogHost
    {
        public object? Dialog { get; private set; }

        public InvalidOperationException Failure { get; } = new("The window failed.");

        public Task ShowAsync(object dialog, CancellationToken cancellationToken)
        {
            Dialog = dialog;
            return Task.FromException(Failure);
        }
    }

    /// <summary>
    /// Context that never runs a callback on its own: the test drains it one at a time, which is what makes
    /// a continuation that escaped to the thread pool visible — the queue empties while the task is unfinished.
    /// </summary>
    private sealed class PumpingSynchronizationContext : SynchronizationContext
    {
        private readonly Queue<(SendOrPostCallback Callback, object? State)> _queue = new();

        public int Pending
        {
            get
            {
                lock (_queue)
                {
                    return _queue.Count;
                }
            }
        }

        public override void Post(SendOrPostCallback d, object? state)
        {
            lock (_queue)
            {
                _queue.Enqueue((d, state));
            }
        }

        public void RunOne()
        {
            (SendOrPostCallback Callback, object? State) item;
            lock (_queue)
            {
                item = _queue.Dequeue();
            }

            item.Callback(item.State);
        }
    }
}
