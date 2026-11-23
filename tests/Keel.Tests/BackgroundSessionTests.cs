using Keel.Abstractions;
using Keel.Models;
using Keel.Services;
using Keel.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// The background session: the state machine every head shares, the no-op of a platform that cannot keep a
/// process alive, and the registration the core performs.
/// </summary>
/// <remarks>
/// The platform hooks of <see cref="BackgroundSessionBase"/> are the only part replaced; the transitions, the
/// repeated start, the harmless stop and the event are the real code.
/// </remarks>
public class BackgroundSessionTests
{
    [Fact]
    public async Task Start_TurnsRunningAndAsksThePlatformOnce()
    {
        var session = new Probe();

        Assert.True(await session.StartAsync(Request("sync")));

        Assert.True(session.IsRunning);
        Assert.Equal(1, session.Starts);
        Assert.Equal("sync", session.LastRequest?.Reason);
    }

    [Fact]
    public async Task Start_WhileRunningUpdatesTheRequestWithoutASecondPlatformStart()
    {
        var session = new Probe();

        await session.StartAsync(Request("sync"));

        Assert.True(await session.StartAsync(Request("call")));

        Assert.True(session.IsRunning);
        Assert.Equal(1, session.Starts);
        Assert.Equal(1, session.Updates);
        Assert.Equal("call", session.LastRequest?.Reason);
    }

    [Fact]
    public async Task Start_ConcurrentCallsReachThePlatformOnce()
    {
        var session = new Probe { HoldStart = true };

        var first = session.StartAsync(Request("sync"));
        await session.Started.Task;
        var second = session.StartAsync(Request("call"));

        session.Release();

        Assert.True(await first);
        Assert.True(await second);
        Assert.Equal(1, session.Starts);
        Assert.Equal(1, session.Updates);
        Assert.Equal("call", session.LastRequest?.Reason);
    }

    [Fact]
    public async Task Start_ReportsAFailureWhenTheSystemStopsTheSessionDuringTheUpdate()
    {
        var session = new Probe { EndOnUpdate = BackgroundSessionStopReason.Interrupted };
        await session.StartAsync(Request("sync"));
        BackgroundSessionStoppedEventArgs? seen = null;
        session.Stopped += (_, e) => seen = e;

        Assert.False(await session.StartAsync(Request("call")));

        Assert.False(session.IsRunning);
        Assert.NotNull(seen);
        Assert.Equal(BackgroundSessionStopReason.Interrupted, seen.Reason);
    }

    [Fact]
    public async Task Start_CancelledBeforeItBeginsDoesNothing()
    {
        var session = new Probe();
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
          () => session.StartAsync(Request(), source.Token));

        Assert.False(session.IsRunning);
        Assert.Equal(0, session.Starts);
    }

    [Fact]
    public async Task Stop_WithoutStartDoesNothing()
    {
        var session = new Probe();

        await session.StopAsync();

        Assert.False(session.IsRunning);
        Assert.Equal(0, session.Stops);
    }

    [Fact]
    public async Task Stop_EndsTheSessionWithoutReportingItAsASystemStop()
    {
        var session = new Probe();
        await session.StartAsync(Request());
        var raised = 0;
        session.Stopped += (_, _) => raised++;

        await session.StopAsync();

        Assert.False(session.IsRunning);
        Assert.Equal(1, session.Stops);
        Assert.Equal(0, raised);
    }

    [Fact]
    public async Task Stop_IgnoresTheStopThePlatformReportsWhileStopping()
    {
        var session = new Probe { ReportDuringStop = true };
        await session.StartAsync(Request());
        var raised = 0;
        session.Stopped += (_, _) => raised++;

        await session.StopAsync();

        Assert.False(session.IsRunning);
        Assert.Equal(1, session.Stops);
        Assert.Equal(0, raised);
    }

    [Fact]
    public async Task SystemStop_ClearsRunningAndCarriesTheReason()
    {
        var session = new Probe();
        await session.StartAsync(Request());
        BackgroundSessionStoppedEventArgs? seen = null;
        session.Stopped += (_, e) => seen = e;

        session.End(BackgroundSessionStopReason.ServiceLimit, "six hours");

        Assert.False(session.IsRunning);
        Assert.NotNull(seen);
        Assert.Equal(BackgroundSessionStopReason.ServiceLimit, seen.Reason);
        Assert.Equal("six hours", seen.Message);
    }

    [Fact]
    public async Task SystemStop_WhenIdleIsIgnored()
    {
        var session = new Probe();
        var raised = 0;
        session.Stopped += (_, _) => raised++;

        session.End(BackgroundSessionStopReason.Interrupted);

        Assert.False(session.IsRunning);
        Assert.Equal(0, raised);
    }

    [Fact]
    public async Task SystemStop_AfterAStopIsNotReportedTwice()
    {
        var session = new Probe();
        await session.StartAsync(Request());
        await session.StopAsync();
        var raised = 0;
        session.Stopped += (_, _) => raised++;

        session.End(BackgroundSessionStopReason.Interrupted);

        Assert.Equal(0, raised);
    }

    [Fact]
    public async Task RefusedStart_LeavesTheSessionIdleAndReportsTheReason()
    {
        var session = new Probe
        {
            AcceptsStart = false,
            EndOnStart = BackgroundSessionStopReason.SystemRestricted,
        };
        BackgroundSessionStoppedEventArgs? seen = null;
        session.Stopped += (_, e) => seen = e;

        Assert.False(await session.StartAsync(Request()));

        Assert.False(session.IsRunning);
        Assert.NotNull(seen);
        Assert.Equal(BackgroundSessionStopReason.SystemRestricted, seen.Reason);
    }

    [Fact]
    public async Task SystemStop_DuringStartWinsOverASuccessfulAnswer()
    {
        var session = new Probe { EndOnStart = BackgroundSessionStopReason.PermissionDenied };

        Assert.False(await session.StartAsync(Request()));

        Assert.False(session.IsRunning);
    }

    [Fact]
    public async Task Unsupported_EveryCallIsANoOpWithoutAnException()
    {
        var session = new Probe { Supported = false };
        var raised = 0;
        session.Stopped += (_, _) => raised++;

        Assert.False(await session.StartAsync(Request()));
        await session.StopAsync();
        session.End(BackgroundSessionStopReason.Interrupted);

        Assert.False(session.IsSupported);
        Assert.False(session.IsRunning);
        Assert.Equal(0, session.Starts);
        Assert.Equal(0, session.Stops);
        Assert.Equal(0, raised);
    }

    [Fact]
    public async Task Noop_ReportsUnsupportedAndRefusesEveryStart()
    {
        var session = new NoopBackgroundSession();
        var raised = 0;
        session.Stopped += (_, _) => raised++;

        Assert.False(session.IsSupported);
        Assert.False(session.IsRunning);
        Assert.False(await session.StartAsync(Request()));
        await session.StopAsync();

        Assert.False(session.IsRunning);
        Assert.Equal(0, raised);
    }

    [Fact]
    public async Task Noop_RejectsAMissingRequest()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(
          () => new NoopBackgroundSession().StartAsync(null!));
    }

    [Fact]
    public void Request_RejectsAnEmptyReasonOrTitle()
    {
        Assert.Throws<ArgumentException>(() => new BackgroundSessionRequest(" ", "Sync"));
        Assert.Throws<ArgumentException>(() => new BackgroundSessionRequest("sync", " "));
        Assert.Null(new BackgroundSessionRequest("sync", "Sync").Body);
    }

    [Fact]
    public void AddKeel_RegistersTheNoopSession()
    {
        using var provider = TestServices.Build();

        var session = provider.GetRequiredService<IBackgroundSession>();

        Assert.IsType<NoopBackgroundSession>(session);
        Assert.False(session.IsSupported);
    }

    private static BackgroundSessionRequest Request(string reason = "sync") =>
      new(reason, "Sync", "Uploading the queue");

    /// <summary>
    /// A head whose platform hooks the test drives itself: everything a caller sees is the real state machine.
    /// </summary>
    private sealed class Probe : BackgroundSessionBase
    {
        private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public bool Supported { get; init; } = true;

        public bool AcceptsStart { get; init; } = true;

        public BackgroundSessionStopReason? EndOnStart { get; init; }

        public BackgroundSessionStopReason? EndOnUpdate { get; init; }

        public bool ReportDuringStop { get; init; }

        public bool HoldStart { get; init; }

        public int Starts { get; private set; }

        public int Updates { get; private set; }

        public int Stops { get; private set; }

        public BackgroundSessionRequest? LastRequest { get; private set; }

        public TaskCompletionSource Started { get; } =
          new(TaskCreationOptions.RunContinuationsAsynchronously);

        public override bool IsSupported => Supported;

        public void Release() => _gate.TrySetResult();

        public void End(BackgroundSessionStopReason reason, string? message = null) =>
          ReportStopped(reason, message);

        protected override async Task<bool> StartCoreAsync(
          BackgroundSessionRequest request,
          CancellationToken cancellationToken)
        {
            Starts++;
            LastRequest = request;
            Started.TrySetResult();

            if (HoldStart)
            {
                await _gate.Task;
            }

            if (EndOnStart is { } reason)
            {
                End(reason);
            }

            return AcceptsStart;
        }

        protected override Task UpdateCoreAsync(
          BackgroundSessionRequest request,
          CancellationToken cancellationToken)
        {
            Updates++;
            LastRequest = request;

            if (EndOnUpdate is { } reason)
            {
                End(reason);
            }

            return Task.CompletedTask;
        }

        protected override Task StopCoreAsync(CancellationToken cancellationToken)
        {
            Stops++;

            if (ReportDuringStop)
            {
                End(BackgroundSessionStopReason.Interrupted);
            }

            return Task.CompletedTask;
        }
    }
}
