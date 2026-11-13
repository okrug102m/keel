using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// Tracks the window view models created by the container: calls <c>OnCreated</c> right after
/// construction and <c>OnDestroy</c> when the provider is _disposed. Without it a window view model
/// would never run its startup logic.
/// </summary>
internal sealed class WindowViewModelLifetime : IDisposable
{
    private readonly List<IWindowViewModel> _viewModels = new List<IWindowViewModel>();
    private bool _disposed;

    internal void Track(IWindowViewModel viewModel)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        _viewModels.Add(viewModel);
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);

        if (_disposed)
        {
            return;
        }

        _disposed = true;
        for (var index = _viewModels.Count - 1; index >= 0; index--)
        {
            try
            {
                _viewModels[index].OnDestroy();
            }
            catch
            {
                // One broken window view model must not stop the container shutdown.
            }
        }

        _viewModels.Clear();
    }
}
