using Keel.Commands;

namespace Keel.Tests;

[Collection(KeelRuntimeSharedState.Name)]
public class AsyncRelayCommandTests
{
    private static Task WaitUntilIdle(AsyncRelayCommand command)
    {
        var finished = new TaskCompletionSource();
        command.CanExecuteChanged += (_, _) =>
        {
            if (!command.IsExecuting)
            {
                finished.TrySetResult();
            }
        };

        return finished.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Execute_RunsTheTask_AndRestoresCanExecute()
    {
        var runs = 0;
        var release = new TaskCompletionSource();
        var command = new AsyncRelayCommand(async () =>
        {
            runs++;
            await release.Task;
        });

        var idle = WaitUntilIdle(command);
        command.Execute(null);

        Assert.True(command.IsExecuting);
        Assert.False(command.CanExecute(null));

        release.SetResult();
        await idle;

        Assert.Equal(1, runs);
        Assert.False(command.IsExecuting);
        Assert.True(command.CanExecute(null));
    }

    [Fact]
    public async Task Execute_WhileRunning_IsIgnored()
    {
        var runs = 0;
        var release = new TaskCompletionSource();
        var command = new AsyncRelayCommand(async () =>
        {
            runs++;
            await release.Task;
        });

        var idle = WaitUntilIdle(command);
        command.Execute(null);
        command.Execute(null);
        command.Execute(null);

        release.SetResult();
        await idle;

        Assert.Equal(1, runs);
    }

    [Fact]
    public async Task Execute_WhenTheTaskFaults_ReportsTheException()
    {
        var failure = new TaskCompletionSource<Exception>();
        var command = new AsyncRelayCommand(() => throw new InvalidOperationException("boom"));
        command.ExecutionFailed += exception => failure.TrySetResult(exception);

        command.Execute(null);

        var reported = await failure.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.IsType<InvalidOperationException>(reported);
        Assert.False(command.IsExecuting);
    }

    [Fact]
    public void Execute_WithFalseCanExecute_DoesNotStartTheTask()
    {
        var runs = 0;
        var command = new AsyncRelayCommand(() =>
        {
            runs++;
            return Task.CompletedTask;
        }, () => false);

        command.Execute(null);

        Assert.Equal(0, runs);
    }

    [Fact]
    public async Task Execute_WhenNobodyListens_ReportsToTheGlobalReceiver()
    {
        var unhandled = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var scope = RuntimeScope.With(unhandledError: exception => unhandled.TrySetResult(exception));
        var command = new AsyncRelayCommand(() => throw new InvalidOperationException("boom"));

        command.Execute(null);

        var reported = await unhandled.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal("boom", reported.Message);
    }

    [Fact]
    public async Task Execute_WhenSubscriberListens_DoesNotReachTheGlobalReceiver()
    {
        var global = 0;
        using var scope = RuntimeScope.With(unhandledError: _ => global++);
        var failure = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        var command = new AsyncRelayCommand(() => throw new InvalidOperationException("boom"));
        command.ExecutionFailed += exception => failure.TrySetResult(exception);

        command.Execute(null);

        await failure.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(0, global);
    }

    [Fact]
    public async Task Cancel_DoesNotReachTheGlobalReceiver()
    {
        var global = 0;
        using var scope = RuntimeScope.With(unhandledError: _ => global++);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var command = new AsyncRelayCommand(async token =>
        {
            started.SetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, token);
        });

        var idle = WaitUntilIdle(command);
        command.Execute(null);
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        command.Cancel();
        await idle;

        Assert.Equal(0, global);
    }
}
