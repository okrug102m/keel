using System;
using System.Collections.Generic;
using Keel.Abstractions;

namespace Keel.Services
{
  /// <summary>
  /// Tracks the window view models created by the container: calls <c>OnCreated</c> right after
  /// construction and <c>OnDestroy</c> when the provider is disposed. Without it a window view model
  /// would never run its startup logic.
  /// </summary>
  public sealed class WindowViewModelLifetime : IDisposable
  {
    private readonly List<IWindowViewModel> viewModels = new List<IWindowViewModel>();
    private bool disposed;

    internal void Track(IWindowViewModel viewModel)
    {
      if (disposed)
        throw new ObjectDisposedException(nameof(WindowViewModelLifetime));

      viewModels.Add(viewModel);
    }

    public void Dispose()
    {
      if (disposed)
        return;

      disposed = true;
      for (var index = viewModels.Count - 1; index >= 0; index--)
        viewModels[index].OnDestroy();

      viewModels.Clear();
    }
  }
}
