using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

public class P1DialogTests
{
    [Fact]
    public async Task Dialog_ReturnsTheTypedResult()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), new ConfirmingHost("typed"));

        var result = await service.ShowAsync<NameDialog, string>();

        Assert.Equal("typed", result);
    }

    [Fact]
    public async Task Dialog_DoesNotRequireTheFrameworkBaseClass()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), new CustomHost());

        var result = await service.ShowAsync<CustomDialog, string>();

        Assert.Equal("custom", result);
    }

    [Fact]
    public async Task Dialog_CancelReturnsDefault()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), new CancellingHost());

        Assert.Null(await service.ShowAsync<NameDialog, string>());
    }

    [Fact]
    public async Task Dialog_HostClosedWithoutResult_ReturnsDefaultAndCompletesSource()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var host = new ClosingHost();
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), host);

        var result = await service.ShowAsync<NameDialog, string>().WaitAsync(TimeSpan.FromSeconds(2));

        Assert.Null(result);
        var dialog = Assert.IsType<NameDialog>(host.Dialog);
        Assert.True(dialog.Result.IsCompletedSuccessfully);
        Assert.Null(await dialog.Result);
    }

    [Fact]
    public async Task AddKeel_RegistersDialogService_AndTheDefaultHostFailsLoudly()
    {
        var services = new ServiceCollection();
        services.AddKeel();
        await using var provider = services.BuildServiceProvider();

        var service = provider.GetRequiredService<IDialogService>();

        await Assert.ThrowsAsync<NotSupportedException>(() => service.ShowAsync<NameDialog, string>());
    }

    public sealed class CustomDialog : ViewModel, IDialogResultSource<string>, IDialogResultSource
    {
        private readonly TaskCompletionSource<string?> _result =
          new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<string?> Result => _result.Task;

        Task IDialogResultSource.Result => _result.Task;

        Task<object?> IDialogResultSource.BoxedResult => BoxAsync();

        public void Confirm(string value) => _result.TrySetResult(value);

        private async Task<object?> BoxAsync() => await Result.ConfigureAwait(false);
    }

    public sealed class NameDialog : DialogViewModel<string>
    {
        public void Confirm(string value) => Close(value);

        public void Decline() => Cancel();
    }

    private sealed class ConfirmingHost : IDialogHost
    {
        private readonly string _value;

        public ConfirmingHost(string value)
        {
            _value = value;
        }

        public Task ShowAsync(object dialog, CancellationToken cancellationToken)
        {
            ((NameDialog)dialog).Confirm(_value);
            return Task.CompletedTask;
        }
    }

    private sealed class CustomHost : IDialogHost
    {
        public Task ShowAsync(object dialog, CancellationToken cancellationToken)
        {
            ((CustomDialog)dialog).Confirm("custom");
            return Task.CompletedTask;
        }
    }

    private sealed class ClosingHost : IDialogHost
    {
        public object? Dialog { get; private set; }

        public Task ShowAsync(object dialog, CancellationToken cancellationToken)
        {
            _ = cancellationToken;
            Dialog = dialog;
            return Task.CompletedTask;
        }
    }

    private sealed class CancellingHost : IDialogHost
    {
        public Task ShowAsync(object dialog, CancellationToken cancellationToken)
        {
            ((NameDialog)dialog).Decline();
            return Task.CompletedTask;
        }
    }
}
