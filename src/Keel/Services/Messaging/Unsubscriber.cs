namespace Keel.Services.Messaging;

/// <summary>Runs an unsubscribe action once, whichever path disposes the subscription first.</summary>
internal sealed class Unsubscriber : IDisposable
{
    private Action? _dispose;

    public Unsubscriber(Action dispose)
    {
        _dispose = dispose;
    }

    public void Dispose()
    {
        var dispose = Interlocked.Exchange(ref _dispose, null);

        dispose?.Invoke();
    }
}
