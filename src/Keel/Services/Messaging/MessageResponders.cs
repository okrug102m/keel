namespace Keel.Services.Messaging;

/// <summary>
/// The request/response half of the messenger: one responder per request/response pair, the last one wins.
/// It has its own lock, so a long request never blocks subscription bookkeeping.
/// </summary>
internal sealed class MessageResponders
{
    private readonly object _gate = new();
    private readonly Dictionary<(Type Request, Type Response), List<object>> _responders = new();

    public IDisposable Respond<TRequest, TResponse>(Func<TRequest, TResponse> responder)
    {
        ArgumentNullException.ThrowIfNull(responder);

        var key = (typeof(TRequest), typeof(TResponse));
        object entry = responder;

        lock (_gate)
        {
            if (!_responders.TryGetValue(key, out var list))
            {
                list = [];
                _responders.Add(key, list);
            }

            list.Add(entry);
        }

        return new Unsubscriber(() =>
        {
            lock (_gate)
            {
                if (_responders.TryGetValue(key, out var list))
                {
                    list.Remove(entry);

                    if (list.Count == 0)
                    {
                        _responders.Remove(key);
                    }
                }
            }
        });
    }

    public Task<TResponse> RequestAsync<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken)
    {
        Func<TRequest, TResponse>? responder;

        lock (_gate)
        {
            responder = _responders.TryGetValue((typeof(TRequest), typeof(TResponse)), out var list) && list.Count > 0
              ? list[^1] as Func<TRequest, TResponse>
              : null;
        }

        if (responder is null)
        {
            throw new InvalidOperationException(
              $"No responder is registered for {typeof(TRequest).Name} -> {typeof(TResponse).Name}.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        // A responder is synchronous, but the API is task based: a throwing responder must surface as a
        // faulted task, not as a synchronous exception the caller cannot await.
        try
        {
            return Task.FromResult(responder(request));
        }
        catch (Exception exception)
        {
            return Task.FromException<TResponse>(exception);
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _responders.Clear();
        }
    }
}
