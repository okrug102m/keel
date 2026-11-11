using Keel.Testing;
using Keel.ViewModels;

namespace Keel.Tests;

public class KeelTestingPackageTests
{
    [Fact]
    public void RecordingDispatcher_QueuesUntilDrained()
    {
        var dispatcher = new RecordingUiDispatcher();

        dispatcher.Post(() => { });

        Assert.Equal(1, dispatcher.Posted);

        dispatcher.RunPending();

        Assert.Equal(1, dispatcher.Posted);
    }

    [Fact]
    public async Task RecordingDispatcher_InvokeAsync_CompletesWhenDrained()
    {
        var dispatcher = new RecordingUiDispatcher();
        var invoked = false;

        var pending = dispatcher.InvokeAsync(() => invoked = true);

        Assert.False(invoked);
        Assert.False(pending.IsCompleted);

        dispatcher.RunPending();

        await pending.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(invoked);
    }

    [Fact]
    public async Task DelegateDialogHost_LetsTheTestAnswerTheDialog()
    {
        var host = new DelegateDialogHost((dialog, _) =>
        {
            ((AnswerDialog)dialog).Answer("42");
            return Task.CompletedTask;
        });

        var dialog = new AnswerDialog();
        await host.ShowAsync(dialog, CancellationToken.None);

        Assert.Same(dialog, host.Shown);
        Assert.Equal("42", await dialog.Result);
    }

    [Fact]
    public async Task NavigationRecorder_RecordsIntent()
    {
        var recorder = new NavigationRecorder();

        recorder.NavigateTo<AnswerDialog>();
        await recorder.NavigateToAsync<AnswerDialog>("order-1");
        await recorder.BackAsync("done");

        Assert.Equal([typeof(AnswerDialog), typeof(AnswerDialog)], recorder.Navigations);
        Assert.Equal(["order-1"], recorder.Parameters.Cast<object?>());
        Assert.Equal(["done"], recorder.Results.Cast<object?>());
        Assert.Equal(1, recorder.Backs);
    }

    private sealed class AnswerDialog : DialogViewModel<string>
    {
        public void Answer(string value) => Close(value);
    }
}
