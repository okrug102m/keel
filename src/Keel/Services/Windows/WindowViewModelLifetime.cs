

namespace Keel.Services.Windows;

/// <summary>
/// Tracks the window view models created by the container: calls <c>OnCreated</c> right after
/// construction and <c>OnDestroy</c> when the provider is _disposed. Without it a window view model
/// would never run its startup logic.
/// </summary>
public sealed class WindowViewModelLifetime : IDisposable
{
    private readonly List<ObjectLifetime> _lifetimes = [];
    private bool _disposed;

    internal ObjectLifetime Track(IWindowViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ObjectDisposedException.ThrowIf(_disposed, this);

        var lifetime = new ObjectLifetime(viewModel);
        _lifetimes.Add(lifetime);

        return lifetime;
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);

        if (_disposed)
        {
            return;
        }

        _disposed = true;
        for (var index = _lifetimes.Count - 1; index >= 0; index--)
        {
            try
            {
                _lifetimes[index].Dispose();
            }
            catch
            {
                // One broken window view model must not stop the container shutdown.
            }
        }

        _lifetimes.Clear();
    }
}
