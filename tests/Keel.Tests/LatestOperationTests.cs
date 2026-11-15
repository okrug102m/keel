using Keel.Services;

namespace Keel.Tests;

[Collection(KeelRuntimeSharedState.Name)]
public class LatestOperationTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task StartingANewRun_CancelsThePreviousOne()
    {
        List<CancellationToken> tokens = [];
        var operation = new LatestOperation();

        var first = operation.RunAsync(async token =>
        {
            tokens.Add(token);
            await Task.Delay(System.Threading.Timeout.InfiniteTimeSpan, token);
        });

        var second = operation.RunAsync(async token =>
        {
            tokens.Add(token);
            await Task.Delay(System.Threading.Timeout.InfiniteTimeSpan, token);
        });

        await first.WaitAsync(Timeout);

        Assert.True(tokens[0].IsCancellationRequested);
        Assert.True(operation.IsRunning);
        Assert.Same(second, operation.Completion);

        operation.Cancel();
        await second.WaitAsync(Timeout);

        Assert.False(operation.IsRunning);
    }

    [Fact]
    public async Task CompletedPreviousRun_DoesNotClearTheRunningFlag()
    {
        var operation = new LatestOperation();
        var firstGate = new TaskCompletionSource();
        var secondGate = new TaskCompletionSource();

        var first = operation.RunAsync(_ => firstGate.Task);
        var second = operation.RunAsync(_ => secondGate.Task);

        firstGate.SetResult();
        await first.WaitAsync(Timeout);

        Assert.True(operation.IsRunning);
        Assert.Same(second, operation.Completion);

        secondGate.SetResult();
        await second.WaitAsync(Timeout);

        Assert.False(operation.IsRunning);
    }

    [Fact]
    public async Task Failure_ReachesTheHandler()
    {
        var failed = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        var operation = new LatestOperation(exception => failed.TrySetResult(exception));

        await operation.RunAsync(_ => throw new InvalidOperationException("boom")).WaitAsync(Timeout);

        var reported = await failed.Task.WaitAsync(Timeout);
        Assert.Equal("boom", reported.Message);
        Assert.False(operation.IsRunning);
    }

    [Fact]
    public async Task Failure_WithoutHandler_ReachesTheGlobalReceiver()
    {
        var unhandled = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var scope = RuntimeScope.With(unhandledError: exception => unhandled.TrySetResult(exception));
        var operation = new LatestOperation();

        await operation.RunAsync(_ => throw new InvalidOperationException("boom")).WaitAsync(Timeout);

        Assert.Equal("boom", (await unhandled.Task.WaitAsync(Timeout)).Message);
    }

    [Fact]
    public async Task Cancellation_IsNotReported()
    {
        var reported = 0;
        var operation = new LatestOperation(_ => reported++);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var run = operation.RunAsync(async token =>
        {
            started.SetResult();
            await Task.Delay(System.Threading.Timeout.InfiniteTimeSpan, token);
        });

        await started.Task.WaitAsync(Timeout);
        operation.Cancel();
        await run.WaitAsync(Timeout);

        Assert.Equal(0, reported);
    }

    [Fact]
    public async Task DisposedOperation_RefusesToStart()
    {
        var operation = new LatestOperation();
        operation.Dispose();

        await Assert.ThrowsAsync<ObjectDisposedException>(() => operation.RunAsync(_ => Task.CompletedTask));
    }
}
