using System.Runtime.ExceptionServices;
using Keel.Abstractions;
using Keel.Diagnostics;
using Keel.Extensions;
using Keel.Models;
using Keel.Services;
using Keel.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// The events of the ports reach a handler on the UI thread by default: a platform callback that arrives on
/// another thread is marshalled through <see cref="IUiDispatcher"/>, so a handler may change the view model
/// directly. <see cref="KeelRuntime.RaisePortEventsOnUiThread"/> = <c>false</c> keeps the thread of the platform.
/// </summary>
[Collection(KeelRuntimeSharedState.Name)]
public class PortEventsUiThreadTests
{
    [Fact]
    public void Connectivity_BackgroundCallback_ReachesTheUiThread()
    {
        using var scope = RuntimeScope.With();
        var dispatcher = new RecordingUiDispatcher();
        var service = new ConnectivityProbe(false, dispatcher);
        var raised = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handlerThread = 0;

        service.ConnectivityChanged += (_, _) =>
        {
            handlerThread = Environment.CurrentManagedThreadId;
            raised.TrySetResult();
        };

        var platformThread = RunOnBackgroundThread(() => service.Report(true));

        Assert.False(raised.Task.IsCompleted);
        Assert.True(service.IsOnline);
        Assert.Equal(1, dispatcher.Posted);

        dispatcher.RunPending();

        Assert.True(raised.Task.IsCompleted);
        Assert.Equal(Environment.CurrentManagedThreadId, handlerThread);
        Assert.NotEqual(platformThread, handlerThread);
    }

    [Fact]
    public void Connectivity_WithTheOptionOff_KeepsTheThreadOfThePlatform()
    {
        using var scope = RuntimeScope.With(raisePortEventsOnUiThread: false);
        var dispatcher = new RecordingUiDispatcher();
        var service = new ConnectivityProbe(false, dispatcher);
        var raised = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handlerThread = 0;

        service.ConnectivityChanged += (_, _) =>
        {
            handlerThread = Environment.CurrentManagedThreadId;
            raised.TrySetResult();
        };

        var platformThread = RunOnBackgroundThread(() => service.Report(true));

        Assert.True(raised.Task.IsCompleted);
        Assert.Equal(platformThread, handlerThread);
        Assert.Equal(0, dispatcher.Posted);
    }

    [Fact]
    public async Task BackgroundSession_PlatformStop_ReachesTheUiThread()
    {
        using var scope = RuntimeScope.With();
        var dispatcher = new RecordingUiDispatcher();
        using var session = new SessionProbe(dispatcher);
        var raised = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handlerThread = 0;
        var runningAtTheHandler = true;

        Assert.True(await session.StartAsync(new BackgroundSessionRequest("sync", "Sync")));

        session.Stopped += (_, _) =>
        {
            handlerThread = Environment.CurrentManagedThreadId;
            runningAtTheHandler = session.IsRunning;
            raised.TrySetResult();
        };

        var platformThread = RunOnBackgroundThread(() =>
          session.End(BackgroundSessionStopReason.Interrupted, "the system stopped the service"));

        Assert.False(raised.Task.IsCompleted);
        Assert.False(session.IsRunning);
        Assert.Equal(1, dispatcher.Posted);

        dispatcher.RunPending();

        Assert.True(raised.Task.IsCompleted);
        Assert.Equal(Environment.CurrentManagedThreadId, handlerThread);
        Assert.NotEqual(platformThread, handlerThread);
        Assert.False(runningAtTheHandler);
    }

    [Fact]
    public async Task BackgroundSession_WithTheOptionOff_KeepsTheThreadOfThePlatform()
    {
        using var scope = RuntimeScope.With(raisePortEventsOnUiThread: false);
        var dispatcher = new RecordingUiDispatcher();
        using var session = new SessionProbe(dispatcher);
        var raised = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var handlerThread = 0;

        Assert.True(await session.StartAsync(new BackgroundSessionRequest("sync", "Sync")));

        session.Stopped += (_, _) =>
        {
            handlerThread = Environment.CurrentManagedThreadId;
            raised.TrySetResult();
        };

        var platformThread = RunOnBackgroundThread(() =>
          session.End(BackgroundSessionStopReason.ServiceLimit, "six hours"));

        Assert.True(raised.Task.IsCompleted);
        Assert.Equal(platformThread, handlerThread);
        Assert.Equal(0, dispatcher.Posted);
    }

    [Fact]
    public void Connectivity_HandlerChangesTheModelWithoutAViolationOfTheGuard()
    {
        var reported = new List<Exception>();
        using var scope = RuntimeScope.With(unhandledError: reported.Add);
        var previous = UiThreadGuard.IsUiThread;
        var enabled = UiThreadGuard.Enabled;
        var dispatcher = new RecordingUiDispatcher();
        var service = new ConnectivityProbe(false, dispatcher);
        var model = new Model();
        var uiThread = Environment.CurrentManagedThreadId;

        UiThreadGuard.IsUiThread = () => Environment.CurrentManagedThreadId == uiThread;
        UiThreadGuard.Enabled = true;
        UiThreadGuard.Reset();

        try
        {
            service.ConnectivityChanged += (_, _) => model.Value = 1;

            RunOnBackgroundThread(() => service.Report(true));
            dispatcher.RunPending();

            Assert.Equal(1, model.Value);
            Assert.Empty(reported);
        }
        finally
        {
            UiThreadGuard.Enabled = enabled;
            UiThreadGuard.IsUiThread = previous;
            UiThreadGuard.Reset();
        }
    }

    [Fact]
    public void ConfigureKeel_AppliesTheOptOut()
    {
        using var scope = RuntimeScope.With();
        var services = new ServiceCollection();

        services.ConfigureKeel(options => options.RaisePortEventsOnUiThread = false);

        Assert.False(KeelRuntime.RaisePortEventsOnUiThread);
    }

    [Fact]
    public void ConfigureKeel_KeepsTheDefaultWithoutTheSetting()
    {
        using var scope = RuntimeScope.With();
        var services = new ServiceCollection();

        services.ConfigureKeel(_ => { });

        Assert.True(KeelRuntime.RaisePortEventsOnUiThread);
    }

    private static int RunOnBackgroundThread(Action action)
    {
        var threadId = 0;
        Exception? failure = null;

        var thread = new Thread(() =>
        {
            threadId = Environment.CurrentManagedThreadId;

            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        })
        {
            IsBackground = true,
            Name = "Keel test platform thread",
        };

        thread.Start();
        thread.Join();

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return threadId;
    }

    private sealed class ConnectivityProbe(bool isOnline, IUiDispatcher dispatcher)
      : ConnectivityServiceBase(isOnline, dispatcher)
    {
        public void Report(bool value) => Update(value);

        protected override void StartListening()
        {
        }

        protected override void StopListening()
        {
        }
    }

    private sealed class SessionProbe(IUiDispatcher dispatcher) : BackgroundSessionBase(dispatcher)
    {
        public void End(BackgroundSessionStopReason reason, string? message = null) =>
          ReportStopped(reason, message);

        protected override Task<bool> StartCoreAsync(
          BackgroundSessionRequest request,
          CancellationToken cancellationToken) => Task.FromResult(true);

        protected override Task StopCoreAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class Model : BindableBase
    {
        private int _value;

        public int Value
        {
            get => _value;
            set => SetProperty(ref _value, value);
        }
    }
}
