using System.Diagnostics.CodeAnalysis;

namespace Keel.Services.Navigation;

/// <summary>
/// The lock shared by one stack's history, cache and release, plus the queue that lets one stack move at a
/// time and the disposed flag. Keeping them together makes the ordering explicit: the queue is taken before
/// the disposed flag is read.
/// </summary>
[SuppressMessage(
  "Design",
  "CA1001:Types that own disposable fields should be disposable",
  Justification = "The queue is process-lifetime: a caller may still be waiting for its turn when the stack is disposed.")]
internal sealed class NavigationGate
{
    private readonly SemaphoreSlim _mutations = new(1, 1);
    private volatile bool _disposed;

    public Lock Lock { get; } = new();

    public Task WaitAsync(CancellationToken cancellationToken) => _mutations.WaitAsync(cancellationToken);

    public void Release() => _mutations.Release();

    public bool MarkDisposed()
    {
        lock (Lock)
        {
            if (_disposed)
            {
                return false;
            }

            _disposed = true;
            return true;
        }
    }

    public void ThrowIfDisposed(object instance) => ObjectDisposedException.ThrowIf(_disposed, instance);
}
