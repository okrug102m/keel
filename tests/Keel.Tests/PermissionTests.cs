using Keel.Abstractions;
using Keel.Extensions;
using Keel.Models;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// The permission port of the core: the three states of an answer, the decisions every head makes the same way,
/// and the stub a platform without a request registers.
/// </summary>
public class PermissionTests
{
    [Fact]
    public void AddKeel_RegistersTheNoopService()
    {
        var services = new ServiceCollection();
        services.AddKeel(typeof(PermissionTests).Assembly);
        using var provider = services.BuildServiceProvider();

        Assert.IsType<NoopPermissionService>(provider.GetRequiredService<IPermissionService>());
    }

    [Fact]
    public async Task Noop_ReportsThatThePlatformHasNoRequest()
    {
        var service = new NoopPermissionService();

        Assert.Equal(PermissionResult.NotSupported, await service.RequestAsync(Capability.Camera));
        Assert.Equal(PermissionResult.NotSupported, await service.RequestAsync(Capability.Camera | Capability.Microphone));
        Assert.Equal(PermissionResult.NotSupported, await service.RequestAsync(Capability.OpenLink));
        Assert.Equal(PermissionResult.Granted, await service.RequestAsync(Capability.None));
    }

    [Fact]
    public void ExistingCapabilities_KeepTheirValues()
    {
        // A head shipped against an earlier version tests these numbers: adding flags must not move them.
        Assert.Equal(1, (int)Capability.OpenLink);
        Assert.Equal(2, (int)Capability.Share);
        Assert.Equal(4, (int)Capability.Clipboard);
        Assert.Equal(8, (int)Capability.Notifications);
        Assert.Equal(16, (int)Capability.PickFiles);
        Assert.Equal(32, (int)Capability.TakePhoto);
        Assert.Equal(64, (int)Capability.Microphone);
        Assert.Equal(128, (int)Capability.Camera);
    }

    [Fact]
    public void Split_GivesOneValuePerFlag()
    {
        Assert.Equal(
          new[] { Capability.Microphone, Capability.Camera },
          PermissionResults.Split(Capability.Camera | Capability.Microphone));
        Assert.Equal(new[] { Capability.Notifications }, PermissionResults.Split(Capability.Notifications));
        Assert.Empty(PermissionResults.Split(Capability.None));
    }

    [Theory]
    [InlineData(PermissionResult.Granted, PermissionResult.Denied, PermissionResult.Denied)]
    [InlineData(PermissionResult.Denied, PermissionResult.Granted, PermissionResult.Denied)]
    [InlineData(PermissionResult.Denied, PermissionResult.PermanentlyDenied, PermissionResult.PermanentlyDenied)]
    [InlineData(PermissionResult.PermanentlyDenied, PermissionResult.Denied, PermissionResult.PermanentlyDenied)]
    [InlineData(PermissionResult.PermanentlyDenied, PermissionResult.NotSupported, PermissionResult.NotSupported)]
    [InlineData(PermissionResult.Granted, PermissionResult.Granted, PermissionResult.Granted)]
    public void Combine_ReportsTheWorstAnswer(
      PermissionResult first,
      PermissionResult second,
      PermissionResult expected)
    {
        Assert.Equal(expected, PermissionResults.Combine(first, second));
        Assert.Equal(expected, PermissionResults.Combine(second, first));
    }

    [Theory]
    [InlineData(true, true, PermissionResult.Granted)]
    [InlineData(true, false, PermissionResult.Granted)]
    [InlineData(false, true, PermissionResult.Denied)]
    [InlineData(false, false, PermissionResult.PermanentlyDenied)]
    public void FromAnswer_KeepsDeniedApartFromPermanent(bool granted, bool canAskAgain, PermissionResult expected) =>
      Assert.Equal(expected, PermissionResults.FromAnswer(granted, canAskAgain));

    [Theory]
    [InlineData("granted", PermissionResult.Granted)]
    [InlineData("denied", PermissionResult.PermanentlyDenied)]
    [InlineData("", PermissionResult.NotSupported)]
    [InlineData(null, PermissionResult.NotSupported)]
    [InlineData("unknown", PermissionResult.NotSupported)]
    public void FromWebPermissionState_MapsTheStatesOfThePage(string? state, PermissionResult expected) =>
      Assert.Equal(expected, PermissionResults.FromWebPermissionState(state));

    [Theory]
    [InlineData("prompt")]
    [InlineData("default")]
    public void FromWebPermissionState_AsksWhenNobodyHasDecided(string state) =>
      Assert.Null(PermissionResults.FromWebPermissionState(state));

    [Fact]
    public async Task Request_AsksEveryFlagAndReportsTheWorstAnswer()
    {
        var service = new Probe(capability => capability == Capability.Microphone
          ? PermissionResult.Denied
          : PermissionResult.Granted);

        var result = await service.RequestAsync(Capability.Camera | Capability.Microphone);

        Assert.Equal(PermissionResult.Denied, result);
        Assert.Equal(new[] { Capability.Microphone, Capability.Camera }, service.Asked);
    }

    [Fact]
    public async Task Request_StopsAfterAPermanentRefusal()
    {
        var service = new Probe(capability => capability == Capability.Microphone
          ? PermissionResult.PermanentlyDenied
          : PermissionResult.Granted);

        var result = await service.RequestAsync(Capability.Microphone | Capability.Camera);

        Assert.Equal(PermissionResult.PermanentlyDenied, result);
        Assert.Equal(new[] { Capability.Microphone }, service.Asked);
    }

    [Fact]
    public async Task Request_AsksAgainAfterARefusalThatCanBeRetried()
    {
        var refusal = true;
        var service = new Probe(_ => refusal ? PermissionResult.Denied : PermissionResult.Granted);

        Assert.Equal(PermissionResult.Denied, await service.RequestAsync(Capability.Microphone));

        refusal = false;

        Assert.Equal(PermissionResult.Granted, await service.RequestAsync(Capability.Microphone));
        Assert.Equal(2, service.Asked.Count);
    }

    [Fact]
    public async Task Request_ThrowsWhenTheTokenIsAlreadyCancelled()
    {
        var service = new Probe(_ => PermissionResult.Granted);
        using var cancellation = new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
          () => service.RequestAsync(Capability.Camera, cancellation.Token));
        Assert.Empty(service.Asked);
    }

    /// <summary>
    /// A head whose answer is given by the test; it is the platform port, not the logic, so the shared part is
    /// exercised as the real code.
    /// </summary>
    private sealed class Probe(Func<Capability, PermissionResult> answer) : PermissionServiceBase
    {
        public List<Capability> Asked { get; } = [];

        protected override Task<PermissionResult> RequestOneAsync(
          Capability capability,
          CancellationToken cancellationToken)
        {
            Asked.Add(capability);

            return Task.FromResult(answer(capability));
        }
    }
}
