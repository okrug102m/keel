using Keel.Tasks;

namespace Keel.Tests;

[Collection(KeelRuntimeSharedState.Name)]
public class TaskExtensionsTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task FailingTask_ReachesTheHandlerAndTheGlobalReceiver()
    {
        var unhandled = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var scope = RuntimeScope.With(unhandledError: exception => unhandled.TrySetResult(exception));
        var handled = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);

        FailingAsync().FireAndForget(exception => handled.TrySetResult(exception));

        var fromHandler = await handled.Task.WaitAsync(Timeout);
        var fromGlobal = await unhandled.Task.WaitAsync(Timeout);

        Assert.Same(fromHandler, fromGlobal);
        Assert.Equal("boom", fromHandler.Message);
    }

    [Fact]
    public async Task FailingTaskWithResult_ReachesTheHandler()
    {
        using var scope = RuntimeScope.With();
        var handled = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);

        FailingWithResultAsync().FireAndForget(exception => handled.TrySetResult(exception));

        Assert.Equal("boom", (await handled.Task.WaitAsync(Timeout)).Message);
    }

    [Fact]
    public async Task AlreadyFailedTask_ReachesTheHandler()
    {
        using var scope = RuntimeScope.With();
        var handled = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        var task = Task.FromException(new InvalidOperationException("boom"));

        task.FireAndForget(exception => handled.TrySetResult(exception));

        Assert.Equal("boom", (await handled.Task.WaitAsync(Timeout)).Message);
    }

    [Fact]
    public async Task CancelledTask_ReachesNobody()
    {
        // Only the cancellation is counted: a stray background error of another test must not affect this one.
        var reached = 0;
        using var scope = RuntimeScope.With(unhandledError: exception =>
        {
            if (exception is OperationCanceledException)
            {
                Interlocked.Increment(ref reached);
            }
        });
        using var cancellation = new CancellationTokenSource();

        await cancellation.CancelAsync();

        CanceledAsync(cancellation.Token).FireAndForget(exception =>
        {
            if (exception is OperationCanceledException)
            {
                Interlocked.Increment(ref reached);
            }
        });

        await Task.Delay(200);

        Assert.Equal(0, reached);
    }

    [Fact]
    public async Task SuccessfulTask_ReachesNobody()
    {
        using var scope = RuntimeScope.With();
        var reached = 0;

        SuccessAsync().FireAndForget(_ => Interlocked.Increment(ref reached));

        await Task.Delay(200);

        Assert.Equal(0, reached);
    }

    [Fact]
    public async Task ThrowingHandler_KeepsTheOriginalError()
    {
        var unhandled = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var scope = RuntimeScope.With(unhandledError: exception => unhandled.TrySetResult(exception));

        FailingAsync().FireAndForget(_ => throw new InvalidOperationException("handler"));

        Assert.Equal("boom", (await unhandled.Task.WaitAsync(Timeout)).Message);
    }

    [Fact]
    public async Task ThrowingGlobalReceiver_DoesNotCrash()
    {
        using var scope = RuntimeScope.With(unhandledError: _ => throw new InvalidOperationException("receiver"));
        var reached = 0;

        FailingAsync().FireAndForget(_ => Interlocked.Increment(ref reached));

        await Task.Delay(200);

        Assert.Equal(1, reached);
    }

    private static async Task FailingAsync()
    {
        await Task.Yield();

        throw new InvalidOperationException("boom");
    }

    private static async Task<int> FailingWithResultAsync()
    {
        await Task.Yield();

        throw new InvalidOperationException("boom");
    }

    private static async Task SuccessAsync()
    {
        await Task.Yield();
    }

    private static async Task CanceledAsync(CancellationToken cancellationToken)
    {
        await Task.Yield();

        cancellationToken.ThrowIfCancellationRequested();
    }
}
