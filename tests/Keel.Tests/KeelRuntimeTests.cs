using Keel.Models;

namespace Keel.Tests;

[Collection(KeelRuntimeSharedState.Name)]
public class KeelRuntimeTests
{
    [Fact]
    public void TimeProvider_CannotBeNull()
    {
        using var scope = RuntimeScope.With();

        Assert.Throws<ArgumentNullException>(() => KeelRuntime.TimeProvider = null!);
    }

    [Fact]
    public async Task BusyState_UsesTheGlobalFormatter()
    {
        using var scope = RuntimeScope.With(errorText: exception => "failed: " + exception.Message);
        var busy = new BusyState();

        Assert.False(await busy.RunAsync(() => throw new InvalidOperationException("boom")));

        Assert.Equal("failed: boom", busy.Error);
        Assert.IsType<InvalidOperationException>(busy.Exception);
    }

    [Fact]
    public async Task BusyState_LocalFormatterWinsOverTheGlobalOne()
    {
        using var scope = RuntimeScope.With(errorText: _ => "global");
        var busy = new BusyState(_ => "local");

        await busy.RunAsync(() => throw new InvalidOperationException("boom"));

        Assert.Equal("local", busy.Error);
    }

    [Fact]
    public async Task BusyState_WithoutAFormatter_KeepsTheTechnicalMessage()
    {
        using var scope = RuntimeScope.With();
        var busy = new BusyState();

        await busy.RunAsync(() => throw new InvalidOperationException("boom"));

        Assert.Equal("boom", busy.Error);
    }

    [Fact]
    public async Task BusyState_CancellationIsNotAnError()
    {
        using var scope = RuntimeScope.With(errorText: _ => "should not be used");
        var busy = new BusyState();
        using var cancellation = new CancellationTokenSource();

        await cancellation.CancelAsync();

        Assert.False(await busy.RunAsync(token => Task.Delay(Timeout.Infinite, token), cancellation.Token));
        Assert.Null(busy.Error);
        Assert.Null(busy.Exception);
    }

    [Fact]
    public async Task BusyState_ThrowingFormatter_KeepsTheState()
    {
        using var scope = RuntimeScope.With();
        var busy = new BusyState(_ => throw new InvalidOperationException("formatter"));

        Assert.False(await busy.RunAsync(() => throw new InvalidOperationException("boom")));

        Assert.Equal("boom", busy.Error);
        Assert.IsType<InvalidOperationException>(busy.Exception);
    }

    [Fact]
    public async Task BusyState_OnErrorReceivesTheFailureBeforeTheText()
    {
        using var scope = RuntimeScope.With();
        List<Exception> reported = [];
        var busy = new BusyState(_ => "shown", reported.Add);

        Assert.False(await busy.RunAsync(() => throw new InvalidOperationException("boom")));

        var exception = Assert.Single(reported);
        Assert.IsType<InvalidOperationException>(exception);
        Assert.Equal("shown", busy.Error);
        Assert.Same(exception, busy.Exception);
    }

    [Fact]
    public async Task BusyState_OnErrorIsNotCalledForCancellation()
    {
        using var scope = RuntimeScope.With();
        var reported = 0;
        var busy = new BusyState(null, _ => reported++);
        using var cancellation = new CancellationTokenSource();

        await cancellation.CancelAsync();

        Assert.False(await busy.RunAsync(token => Task.Delay(Timeout.Infinite, token), cancellation.Token));
        Assert.Equal(0, reported);
        Assert.Null(busy.Error);
    }

    [Fact]
    public async Task BusyState_ThrowingOnError_KeepsTheOriginalFailure()
    {
        using var scope = RuntimeScope.With(errorText: exception => "text: " + exception.Message);
        var busy = new BusyState(null, _ => throw new InvalidOperationException("handler"));

        Assert.False(await busy.RunAsync(() => throw new InvalidOperationException("boom")));

        Assert.Equal("text: boom", busy.Error);
        Assert.Equal("boom", busy.Exception?.Message);
    }
}
