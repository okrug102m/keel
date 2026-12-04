namespace Keel.Avalonia.Tests;

/// <summary>
/// A dialog window belongs to the UI thread: the host goes through the dispatcher before it creates or shows
/// the window, even when the caller is a background thread.
/// </summary>
public class DialogHostTests
{
    [Fact]
    public async Task ShowAsync_FromBackground_UsesTheDispatcher()
    {
        var dispatcher = new ThrowingDispatcher();

        var exception = await Assert.ThrowsAsync<SentinelException>(
          () => Task.Run(() => new DialogHost(dispatcher, supported: true).ShowAsync(new object(), CancellationToken.None)));

        Assert.True(dispatcher.Called);
        Assert.IsType<SentinelException>(exception);
    }

    private sealed class SentinelException : Exception;

    private sealed class ThrowingDispatcher : IUiDispatcher
    {
        public bool Called { get; private set; }

        public bool IsOnUiThread => false;

        public void Post(Action action) => throw new SentinelException();

        public Task InvokeAsync(Action action) => throw Fail();

        public Task<T> InvokeAsync<T>(Func<T> action) => throw Fail();

        public Task InvokeAsync(Func<Task> action) => throw Fail();

        public void Send(Action action) => throw new SentinelException();

        public T Send<T>(Func<T> action) => throw new SentinelException();

        private SentinelException Fail()
        {
            Called = true;

            return new SentinelException();
        }
    }
}
