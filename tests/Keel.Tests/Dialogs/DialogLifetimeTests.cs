using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// A dialog is a host of the same lifetime as a screen: it gets the token and every hook once, in order, and the
/// token is cancelled only after the asynchronous destroy hook has finished.
/// </summary>
public class DialogLifetimeTests
{
    [Fact]
    public async Task Dialog_RunsEveryHookOnceInOrder_AndCancelsTheTokenAfterDestroy()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var host = new LifetimeHost();
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), host);

        var result = await service.ShowAsync<LifetimeDialog, string>();

        Assert.Equal("done", result);
        Assert.Equal(
          ["created", "createdAsync", "destroyed", "destroyAsync"],
          host.Dialog!.Log);
        Assert.False(host.Dialog.TokenWasCancelledDuringDestroyAsync);
        Assert.True(host.Dialog.LifetimeToken.IsCancellationRequested);
    }

    public sealed class LifetimeDialog : DialogViewModel<string>
    {
        public List<string> Log { get; } = [];

        public bool TokenWasCancelledDuringDestroyAsync { get; private set; }

        public override void OnCreated() => Log.Add("created");

        public override Task OnCreatedAsync(CancellationToken cancellationToken)
        {
            Assert.False(cancellationToken.IsCancellationRequested);
            Log.Add("createdAsync");

            return Task.CompletedTask;
        }

        public override void OnDestroy() => Log.Add("destroyed");

        public override Task OnDestroyAsync(CancellationToken cancellationToken)
        {
            TokenWasCancelledDuringDestroyAsync = cancellationToken.IsCancellationRequested;
            Log.Add("destroyAsync");

            return Task.CompletedTask;
        }

        public void Confirm() => Close("done");
    }

    private sealed class LifetimeHost : IDialogHost
    {
        public LifetimeDialog? Dialog { get; private set; }

        public Task ShowAsync(object dialog, CancellationToken cancellationToken)
        {
            _ = cancellationToken;
            Dialog = (LifetimeDialog)dialog;
            Dialog.Confirm();

            return Task.CompletedTask;
        }
    }
}
