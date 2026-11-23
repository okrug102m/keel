using Keel.Abstractions;

using Keel.Models;

namespace Keel.Tests;

/// <summary>
/// Implementations an application registers itself: each one answers the least the contract allows and never
/// carries the marker of Keel, which is the whole point — a head must leave them in place.
/// </summary>
/// <remarks>
/// The tests compare the instance that answers from the container with the one registered here, so the bodies
/// are deliberately empty. The file is linked into the Avalonia tests as well, which is why the namespace is
/// <c>Keel.Tests</c> and not the one of a single project.
/// </remarks>
public sealed class ApplicationUiDispatcher : IUiDispatcher
{
    public bool IsOnUiThread => true;

    public void Post(Action action) => action();

    public Task InvokeAsync(Action action)
    {
        action();

        return Task.CompletedTask;
    }

    public Task<T> InvokeAsync<T>(Func<T> action) => Task.FromResult(action());

    public Task InvokeAsync(Func<Task> action) => action();

    public void Send(Action action) => action();

    public T Send<T>(Func<T> action) => action();
}

/// <summary>A dialog host of the application.</summary>
public sealed class ApplicationDialogHost : IDialogHost
{
    public Task ShowAsync(object dialog, CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>A picture-in-picture host of the application.</summary>
public sealed class ApplicationPictureInPictureHost : IPictureInPictureHost
{
    public bool IsSupported => false;

    public bool TryEnter(object viewModel) => false;

    public void Exit()
    {
    }
}

/// <summary>Notifications of the application.</summary>
public sealed class ApplicationNotifications : INotificationService
{
    public bool IsSupported => false;

    public event EventHandler<NotificationActivation>? Activated
    {
        add { }
        remove { }
    }

    public Task<bool> RequestPermissionAsync(CancellationToken cancellationToken = default) => Task.FromResult(false);

    public Task ShowAsync(NotificationMessage message, CancellationToken cancellationToken = default) =>
      Task.CompletedTask;

    public Task CancelAsync(string id, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task CancelAllAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public NotificationActivation? TakeActivation() => null;
}

/// <summary>Permissions of the application.</summary>
public sealed class ApplicationPermissions : IPermissionService
{
    public Task<PermissionResult> RequestAsync(
      Capability capability,
      CancellationToken cancellationToken = default) => Task.FromResult(PermissionResult.Granted);
}

/// <summary>Network state of the application.</summary>
public sealed class ApplicationConnectivity : IConnectivityService
{
    public bool IsSupported => false;

    public bool IsOnline => false;

    public event EventHandler<ConnectivityChangedEventArgs>? ConnectivityChanged
    {
        add { }
        remove { }
    }
}

/// <summary>Secure store of the application.</summary>
public sealed class ApplicationSecureStore : ISecureStore
{
    public bool IsSupported => false;

    public ValueTask<string?> GetAsync(string key, CancellationToken cancellationToken = default) =>
      ValueTask.FromResult<string?>(null);

    public ValueTask SetAsync(string key, string value, CancellationToken cancellationToken = default) =>
      ValueTask.CompletedTask;

    public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default) =>
      ValueTask.CompletedTask;
}

/// <summary>Media cache of the application.</summary>
public sealed class ApplicationMediaStore : IMediaBlobStore
{
    public ValueTask<byte[]?> GetAsync(string key, CancellationToken cancellationToken = default) =>
      ValueTask.FromResult<byte[]?>(null);

    public ValueTask SetAsync(string key, byte[] bytes, CancellationToken cancellationToken = default) =>
      ValueTask.CompletedTask;

    public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default) =>
      ValueTask.CompletedTask;

    public ValueTask ClearAsync(CancellationToken cancellationToken = default) => ValueTask.CompletedTask;

    public ValueTask<long> GetSizeAsync(CancellationToken cancellationToken = default) =>
      ValueTask.FromResult(0L);
}

/// <summary>Share sheet of the application.</summary>
public sealed class ApplicationShare : IShareService
{
    public bool IsSupported => false;

    public Task<ShareResult> ShareAsync(
      ShareRequest request,
      CancellationToken cancellationToken = default) => Task.FromResult(ShareResult.Declined);
}

/// <summary>Camera of the application.</summary>
public sealed class ApplicationPhoto : IPhotoService
{
    public bool IsSupported => false;

    public Task<PhotoResult?> TakePhotoAsync(CancellationToken cancellationToken = default) =>
      Task.FromResult<PhotoResult?>(null);
}

/// <summary>Background session of the application.</summary>
public sealed class ApplicationBackgroundSession : IBackgroundSession
{
    public bool IsSupported => false;

    public bool IsRunning => false;

    public event EventHandler<BackgroundSessionStoppedEventArgs>? Stopped
    {
        add { }
        remove { }
    }

    public Task<bool> StartAsync(
      BackgroundSessionRequest request,
      CancellationToken cancellationToken = default) => Task.FromResult(false);

    public Task StopAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}

/// <summary>Window placement store of the application.</summary>
public sealed class ApplicationWindowPlacement : IWindowPlacementStore
{
    public WindowPlacementState? TryGet(string id) => null;

    public void Save(string id, WindowPlacementState state)
    {
    }
}

/// <summary>Web storage of the application.</summary>
public sealed class ApplicationWebStorage : IWebStorage
{
    public ValueTask<string?> GetAsync(string key, CancellationToken cancellationToken = default) =>
      ValueTask.FromResult<string?>(null);

    public ValueTask SetAsync(string key, string value, CancellationToken cancellationToken = default) =>
      ValueTask.CompletedTask;

    public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default) =>
      ValueTask.CompletedTask;

    public ValueTask<IReadOnlyList<string>> KeysAsync(CancellationToken cancellationToken = default) =>
      ValueTask.FromResult<IReadOnlyList<string>>([]);
}

/// <summary>Files of the application.</summary>
public sealed class ApplicationStorage : IAppStorage
{
    public ValueTask<string?> ReadTextAsync(
      AppStorageRoot root,
      string key,
      CancellationToken cancellationToken = default) => ValueTask.FromResult<string?>(null);

    public ValueTask WriteTextAsync(
      AppStorageRoot root,
      string key,
      string text,
      CancellationToken cancellationToken = default) => ValueTask.CompletedTask;

    public ValueTask<bool> ExistsAsync(
      AppStorageRoot root,
      string key,
      CancellationToken cancellationToken = default) => ValueTask.FromResult(false);

    public ValueTask<bool> DeleteAsync(
      AppStorageRoot root,
      string key,
      CancellationToken cancellationToken = default) => ValueTask.FromResult(false);

    public ValueTask<IReadOnlyList<string>> ListAsync(
      AppStorageRoot root,
      string? prefix = null,
      CancellationToken cancellationToken = default) => ValueTask.FromResult<IReadOnlyList<string>>([]);
}

/// <summary>Settings of the application.</summary>
public sealed class ApplicationSettings : ISettingsStore
{
    public int SchemaVersion => 1;

    public ValueTask<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) =>
      ValueTask.FromResult<T?>(default);

    public ValueTask SetAsync<T>(string key, T? value, CancellationToken cancellationToken = default) =>
      ValueTask.CompletedTask;

    public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default) =>
      ValueTask.CompletedTask;
}

/// <summary>Capability set of the application.</summary>
public sealed class ApplicationCapabilities : ICapabilityService
{
    public Capability Supported => Capability.None;
}

/// <summary>Window service of the application.</summary>
public sealed class ApplicationWindows : IWindowService
{
    public IReadOnlyList<object> OpenWindows => [];

    public Task ShowAsync<TViewModel>(bool modal, CancellationToken cancellationToken = default)
      where TViewModel : class => Task.CompletedTask;

    public Task ShowAsync<TViewModel>(WindowOptions? options = null, CancellationToken cancellationToken = default)
      where TViewModel : class => Task.CompletedTask;

    public Task ShowAsync(
      object viewModel,
      WindowOptions? options = null,
      CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task<TResult?> ShowDialogAsync<TResult>(
      object viewModel,
      WindowOptions? options = null,
      CancellationToken cancellationToken = default) => Task.FromResult<TResult?>(default);

    public bool Close(object viewModel, object? result = null) => true;
}

/// <summary>Back chain of the application.</summary>
public sealed class ApplicationBackRouter : IBackRouter
{
    public bool GoBack() => false;
}
