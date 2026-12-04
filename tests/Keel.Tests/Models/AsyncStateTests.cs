
namespace Keel.Tests;

[Collection(KeelRuntimeSharedState.Name)]
public class AsyncStateTests
{
    [Fact]
    public async Task SuccessfulRun_KeepsTheValue()
    {
        var state = new AsyncState<int>();

        var succeeded = await state.RunAsync(_ => Task.FromResult(42));

        Assert.True(succeeded);
        Assert.Equal(42, state.Value);
        Assert.True(state.HasValue);
        Assert.NotNull(state.UpdatedAt);
        Assert.False(state.IsBusy);
        Assert.Null(state.Error);
    }

    [Fact]
    public async Task UpdatedAt_ComesFromTheClockOfTheRuntime()
    {
        var clock = new ManualTimeProvider();

        using var scope = RuntimeScope.With(timeProvider: clock);

        var state = new AsyncState<int>();

        await state.RunAsync(_ => Task.FromResult(1));

        Assert.Equal(clock.GetUtcNow(), state.UpdatedAt);
    }

    [Fact]
    public async Task Value_IsPublishedBeforeTheBusyFlagGoesDown()
    {
        var state = new AsyncState<int>();
        int? seenOnIdle = null;

        state.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(BusyState.IsBusy) && !state.IsBusy)
            {
                seenOnIdle = state.Value;
            }
        };

        Assert.True(await state.RunAsync(_ => Task.FromResult(42)));

        // By the time IsBusy is reset, the new value is already published.
        Assert.Equal(42, seenOnIdle);
    }

    [Fact]
    public async Task Failure_KeepsThePreviousValueAndSetsTheError()
    {
        var state = new AsyncState<int>(exception => $"failed: {exception.Message}");
        await state.RunAsync(_ => Task.FromResult(7));

        var succeeded = await state.RunAsync(_ => throw new InvalidOperationException("boom"));

        Assert.False(succeeded);
        Assert.Equal(7, state.Value);
        Assert.True(state.HasValue);
        Assert.Equal("failed: boom", state.Error);
        Assert.IsType<InvalidOperationException>(state.Exception);
    }

    [Fact]
    public async Task Cancellation_IsNotAnErrorAndKeepsTheValue()
    {
        var state = new AsyncState<int>();
        await state.RunAsync(_ => Task.FromResult(5));
        using var cancellation = new CancellationTokenSource();
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var run = state.RunAsync(
          async token =>
          {
              started.SetResult();
              await Task.Delay(Timeout.InfiniteTimeSpan, token);

              return 0;
          },
          cancellation.Token);

        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await cancellation.CancelAsync();

        Assert.False(await run.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(5, state.Value);
        Assert.Null(state.Error);
    }

    [Fact]
    public async Task Clear_DropsTheValueAndTheError()
    {
        var state = new AsyncState<int>();
        await state.RunAsync(_ => Task.FromResult(3));

        state.Clear();

        Assert.False(state.HasValue);
        Assert.Equal(0, state.Value);
        Assert.Null(state.UpdatedAt);
        Assert.Null(state.Error);
    }

    [Fact]
    public async Task DependsOnTheState_NotifiesEveryMember()
    {
        var viewModel = new OrdersViewModel();
        List<string?> raised = [];
        viewModel.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        await viewModel.Orders.RunAsync(_ => Task.FromResult(2));

        Assert.Contains(nameof(OrdersViewModel.IsEmpty), raised);
        Assert.False(viewModel.IsEmpty);

        await viewModel.Orders.RunAsync(_ => throw new InvalidOperationException("boom"));

        Assert.Contains(nameof(OrdersViewModel.HasError), raised);
        Assert.True(viewModel.HasError);
    }

    [Fact]
    public async Task OverlappingRuns_PublishOnlyTheLatestStartedValue()
    {
        var state = new AsyncState<int>();
        var firstStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var first = state.RunAsync(
          async _ =>
          {
              firstStarted.SetResult();
              await releaseFirst.Task;

              return 1;
          });

        await firstStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));

        var second = state.RunAsync(_ => Task.FromResult(2));
        Assert.True(await second.WaitAsync(TimeSpan.FromSeconds(5)));

        releaseFirst.SetResult();
        Assert.False(await first.WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Equal(2, state.Value);
    }
}

public partial class OrdersViewModel : BindableBase
{
    public AsyncState<int> Orders { get; } = new();

    [DependsOn(nameof(Orders))]
    public bool IsEmpty => !Orders.HasValue || Orders.Value == 0;

    [DependsOn(nameof(Orders))]
    public bool HasError => Orders.Error is not null;
}
