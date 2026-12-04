namespace Keel.Services.Navigation;

/// <summary>
/// Moves one stack: forward navigation, cached navigation and going back. Every public entry takes the gate
/// first, so the history and the cache change under one owner only.
/// </summary>
internal sealed class NavigationMover
{
    private readonly NavigationGate _gate;
    private readonly NavigationStack _stack;
    private readonly NavigationCache _cache;
    private readonly NavigationFactory _factory;
    private readonly NavigationHistory _history;
    private readonly Action<IViewModel> _navigated;
    private readonly object _disposedOwner;

    public NavigationMover(
      NavigationGate gate,
      NavigationStack stack,
      NavigationCache cache,
      NavigationFactory factory,
      NavigationHistory history,
      Action<IViewModel> navigated,
      object disposedOwner)
    {
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _stack = stack ?? throw new ArgumentNullException(nameof(stack));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        _history = history ?? throw new ArgumentNullException(nameof(history));
        _navigated = navigated ?? throw new ArgumentNullException(nameof(navigated));
        _disposedOwner = disposedOwner ?? throw new ArgumentNullException(nameof(disposedOwner));
    }

    public async Task<bool> NavigateAsync(
      Type viewModelType,
      object? parameter,
      bool saveHistory,
      CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(true);

        try
        {
            _gate.ThrowIfDisposed(_disposedOwner);
            return await NavigateExclusiveAsync(viewModelType, parameter, saveHistory, cancellationToken)
              .ConfigureAwait(true);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task BackAsync(object? result, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(true);

        try
        {
            _gate.ThrowIfDisposed(_disposedOwner);
            await BackExclusiveAsync(result, cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task NavigateCachedAsync<T>(object? parameter, CancellationToken cancellationToken)
      where T : IViewModel
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(true);

        try
        {
            _gate.ThrowIfDisposed(_disposedOwner);
            await NavigateCachedExclusiveAsync<T>(parameter, cancellationToken).ConfigureAwait(true);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<bool> NavigateExclusiveAsync(
      Type viewModelType,
      object? parameter,
      bool saveHistory,
      CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!await _history.CanLeaveCurrentAsync(cancellationToken).ConfigureAwait(true))
        {
            return false;
        }

        var previous = _history.Current;
        var wasPaused = previous?.IsPaused == true;

        if (previous is not null)
        {
            await previous.PauseAsync().ConfigureAwait(true);
        }

        var pausedByUs = previous is not null && !wasPaused;
        var historyCleared = false;
        NavigationElement? element = null;

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            element = _factory.Create(viewModelType, parameter, cached: false);

            element.NotifyNavigatedTo();
            element.NotifyCreated();

            // The clear happens after the new screen exists and before it enters the history: a failed
            // creation leaves the old screen current, and a failed clear never leaves the new screen behind.
            if (!saveHistory)
            {
                await _history.ClearAsync().ConfigureAwait(true);
                historyCleared = true;
            }

            _stack.Push(element);
            _navigated(element.ViewModel);

            await element.NotifyCreatedAsync().ConfigureAwait(true);
        }
        catch
        {
            if (element is not null)
            {
                _ = _stack.TryPop(element);

                await NavigationLifetime.DestroyElementAsync(element).ConfigureAwait(true);
            }

            if (pausedByUs && previous is not null && !historyCleared)
            {
                previous.Resume();
                _navigated(previous.ViewModel);
            }

            throw;
        }

        return true;
    }

    private async Task BackExclusiveAsync(object? result, CancellationToken cancellationToken)
    {
        if (!_history.CanGoBack)
        {
            throw new InvalidOperationException(ErrorMessages.NoPreviousScreen);
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (!await _history.CanLeaveCurrentAsync(cancellationToken).ConfigureAwait(true))
        {
            return;
        }

        try
        {
            await _history.RemoveTopAsync().ConfigureAwait(true);
        }
        catch
        {
            _history.Current?.Resume();
            throw;
        }

        var element = _history.Current!;
        element.Resume();
        element.NotifyNavigatedBack(result);
        _navigated(element.ViewModel);
    }

    private async Task NavigateCachedExclusiveAsync<T>(object? parameter, CancellationToken cancellationToken)
      where T : IViewModel
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!await _history.CanLeaveCurrentAsync(cancellationToken).ConfigureAwait(true))
        {
            return;
        }

        if (_cache.Find(typeof(T)) is not { } element)
        {
            element = _factory.Create(typeof(T), parameter, cached: true);
            _cache.Add(typeof(T), element);

            try
            {
                element.NotifyNavigatedTo();
                element.NotifyCreated();
                await element.NotifyCreatedAsync().ConfigureAwait(true);
            }
            catch
            {
                _ = _cache.Remove(typeof(T));

                await NavigationLifetime.DestroyElementAsync(element).ConfigureAwait(true);

                throw;
            }
        }

        if (ReferenceEquals(_history.Current, element))
        {
            return;
        }

        var index = _stack.IndexOf(element);

        if (index >= 0)
        {
            while (_stack.Count > index + 1)
            {
                await _history.RemoveTopAsync().ConfigureAwait(true);
            }
        }
        else
        {
            if (_history.Current is { } previous)
            {
                await previous.PauseAsync().ConfigureAwait(true);
            }

            _stack.Push(element);
        }

        element.Resume();
        _navigated(element.ViewModel);
    }
}
