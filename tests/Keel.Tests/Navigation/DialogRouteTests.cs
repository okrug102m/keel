using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

public class DialogRouteTests
{
    [Fact]
    public async Task ADialogByRoute_ReturnsTheBoxedResult()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), new ConfirmingHost("route"), Dialogs());

        var result = await service.ShowAsync("confirm-name");

        Assert.Equal("route", result);
    }

    [Fact]
    public async Task ADialogByType_ReturnsTheBoxedResult()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), new ConfirmingHost("type"), Dialogs());

        var result = await service.ShowAsync(typeof(NamedDialog));

        Assert.Equal("type", result);
    }

    [Fact]
    public async Task AnUnknownDialogRoute_ReturnsNull()
    {
        using var provider = new ServiceCollection().BuildServiceProvider();
        var service = new DialogService(provider.GetRequiredService<IServiceScopeFactory>(), new ConfirmingHost("never"), Dialogs());

        Assert.Null(await service.ShowAsync("nothing-like-this"));
    }

    [Fact]
    public void TheDialogTable_IsTheGeneratedOne()
    {
        var table = Dialogs();

        Assert.True(table.TryResolve("confirm-name", out var type));
        Assert.Equal(typeof(NamedDialog), type);
        Assert.False(table.TryResolve("Confirm-Name", out _));
    }

    private static Keel.Generated.KeelRegistration.KeelDialogs Dialogs() => new();

    [Dialog("confirm-name")]
    public sealed class NamedDialog : DialogViewModel<string>
    {
        public void Confirm(string value) => Close(value);
    }

    private sealed class ConfirmingHost : DialogHostBase<NamedDialog>
    {
        private readonly string _value;

        public ConfirmingHost(string value) => _value = value;

        protected override void Answer(NamedDialog dialog) => dialog.Confirm(_value);
    }

    private abstract class DialogHostBase<TDialog> : Keel.Abstractions.Views.IDialogHost
      where TDialog : DialogViewModel<string>
    {
        public Task ShowAsync(object dialog, CancellationToken cancellationToken)
        {
            Answer((TDialog)dialog);

            return Task.CompletedTask;
        }

        protected abstract void Answer(TDialog dialog);
    }
}
