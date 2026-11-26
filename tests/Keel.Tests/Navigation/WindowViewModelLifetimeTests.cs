namespace Keel.Tests;

/// <summary>
/// Window view models are tracked by the container: construction runs the created hook and disposal of the
/// tracker runs the destroy hook exactly once and cancels the token.
/// </summary>
public class WindowViewModelLifetimeTests
{
    [Fact]
    public void Track_RunsCreatedOnce_AndDisposeRunsDestroyOnceAndCancelsTheToken()
    {
        var viewModel = new TestWindowViewModel(new FakeNavigationService());
        var tracker = new WindowViewModelLifetime();
        var lifetime = tracker.Track(viewModel);

        lifetime.Created();

        Assert.Equal(1, viewModel.Created);
        Assert.False(viewModel.LifetimeToken.IsCancellationRequested);

        tracker.Dispose();
        tracker.Dispose();

        Assert.Equal(1, viewModel.Destroyed);
        Assert.True(viewModel.LifetimeToken.IsCancellationRequested);
    }
}
