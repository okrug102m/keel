using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

public class KeelTestingPackageTests
{
    [Fact]
    public void WeakReferenceAssert_SeesWhatWasLetGo()
    {
        var reference = CreateAndDrop();

        WeakReferenceAssert.AssertCollected(reference);

        var kept = new object();

        WeakReferenceAssert.AssertAlive(new WeakReference(kept));
        Assert.NotEmpty(kept.ToString() ?? string.Empty);
    }

    [Fact]
    public void WeakReferenceAssert_ReportsWhatIsStillAlive()
    {
        var kept = new object();

        Assert.Throws<InvalidOperationException>(
          () => WeakReferenceAssert.AssertCollected(new WeakReference(kept), "because the test keeps it"));
    }

    private static WeakReference CreateAndDrop()
    {
        var dropped = new object();

        return new WeakReference(dropped);
    }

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

    [Fact]
    public async Task TestOverlayService_ShowsAndClosesLikeTheHost()
    {
        var overlays = new TestOverlayService();
        var viewModel = new object();

        var task = overlays.ShowAsync<object, object>(viewModel, new OverlayOptions { Placement = OverlayPlacement.Bottom });

        Assert.True(overlays.IsOpen);
        Assert.Same(viewModel, Assert.Single(overlays.Shown));
        Assert.Equal(OverlayPlacement.Bottom, overlays.LastOptions?.Placement);

        overlays.Close(viewModel, "closed");

        Assert.False(overlays.IsOpen);
        Assert.Equal("closed", await task.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task TestOverlayService_ClosesTheTopOneAndAppliesNewOptions()
    {
        var overlays = new TestOverlayService();
        var first = new object();
        var second = new object();
        _ = overlays.ShowAsync<object, object>(first, new OverlayOptions());
        _ = overlays.ShowAsync<object, object>(second, new OverlayOptions());

        Assert.True(overlays.Update(first, new OverlayOptions { Placement = OverlayPlacement.TopLeft }));
        overlays.CloseTop();

        Assert.Same(first, Assert.Single(overlays.Shown));
        Assert.False(overlays.Update(second, new OverlayOptions()));
    }

    [Fact]
    public void TestOverlayService_ClosesTheTopMostLayerBeforeTheOneOpenedLater()
    {
        var overlays = new TestOverlayService();
        var pinned = new object();
        var modal = new object();
        _ = overlays.ShowAsync<object, object>(pinned, new OverlayOptions { TopMost = true });
        _ = overlays.ShowAsync<object, object>(modal, new OverlayOptions());

        // The double keeps the order of the real stack, otherwise a view model test would check a wrong layer.
        overlays.CloseTop();

        Assert.Same(modal, Assert.Single(overlays.Shown));
    }

    [Fact]
    public async Task TestOverlayService_CancellationClosesTheOverlay()
    {
        var overlays = new TestOverlayService();
        using var cancellation = new CancellationTokenSource();

        var task = overlays.ShowAsync<object, object>(new object(), null, cancellation.Token);
        await cancellation.CancelAsync();

        Assert.Null(await task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.False(overlays.IsOpen);
    }

    [Fact]
    public void TestServices_RunAViewModelWithoutAUiThread()
    {
        using var provider = TestServices.Build(services => services.AddScoped<TestScreen>());

        Assert.IsAssignableFrom<IUiDispatcher>(provider.GetRequiredService<RecordingUiDispatcher>());

        var navigation = provider.GetRequiredService<INavigationService>();
        navigation.NavigateTo<TestScreen>();

        Assert.IsType<TestScreen>(navigation.Current);
    }

    private sealed class AnswerDialog : DialogViewModel<string>
    {
        public void Answer(string value) => Close(value);
    }
}
