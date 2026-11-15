using Keel.Diagnostics;

namespace Keel.Models;

/// <summary>
/// Collects subscriptions and other disposables that belong to one owner, so it can release them all at
/// once instead of keeping a field per subscription.
/// </summary>
/// <example>
/// <code>
/// private readonly DisposableBag subscriptions = new();
///
/// public override void OnCreated()
/// {
///     subscriptions.Add(Messenger.Subscribe&lt;Saved&gt;(OnSaved));
/// }
///
/// public override void OnDestroy() => subscriptions.Dispose();
/// </code>
/// </example>
public sealed class DisposableBag : IDisposable
{
    private readonly object _gate = new();
    private List<IDisposable>? _items = [];
    private bool _disposed;

    /// <summary>
    /// Adds <paramref name="disposable"/> and returns it, so the call can also be used inline.
    /// </summary>
    /// <exception cref="ObjectDisposedException">The bag is already disposed.</exception>
    public T Add<T>(T disposable)
      where T : IDisposable
    {
        ArgumentNullException.ThrowIfNull(disposable);

        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _items!.Add(disposable);
        }

        return disposable;
    }

    /// <summary>
    /// Disposes everything that was added, most recent first, and keeps the first failure to rethrow after
    /// every item has been released.
    /// </summary>
    public void Dispose()
    {
        List<IDisposable> items;

        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            items = _items!;
            _items = null;
        }

        List<Exception>? errors = null;

        for (var index = items.Count - 1; index >= 0; index--)
        {
            try
            {
                items[index].Dispose();
            }
            catch (Exception exception)
            {
                (errors ??= []).Add(exception);
            }
        }

        if (errors is not null)
        {
            throw new AggregateException(ErrorMessages.DisposablesFailed, errors);
        }
    }
}
