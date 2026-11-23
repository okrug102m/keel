using Keel.Abstractions;
using Keel.Extensions;
using Keel.Models;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// The share and camera ports of the core: the stubs every head without an action registers, the base both
/// platform implementations share, and the answers a page hands back — a cancelled capture and a refused share.
/// </summary>
public class SharePhotoTests
{
    [Fact]
    public void AddKeel_RegistersTheStubs()
    {
        var services = new ServiceCollection();
        services.AddKeel(typeof(SharePhotoTests).Assembly);
        using var provider = services.BuildServiceProvider();

        Assert.IsType<NoopShareService>(provider.GetRequiredService<IShareService>());
        Assert.IsType<NoopPhotoService>(provider.GetRequiredService<IPhotoService>());
    }

    [Fact]
    public async Task Noop_ShareIsUnsupportedAndAnswersDeclined()
    {
        var share = new NoopShareService();

        Assert.False(share.IsSupported);
        Assert.Equal(ShareResult.Declined, await share.ShareAsync(new ShareRequest("text")));
    }

    [Fact]
    public async Task Noop_PhotoIsUnsupportedAndAnswersNull()
    {
        var photo = new NoopPhotoService();

        Assert.False(photo.IsSupported);
        Assert.Null(await photo.TakePhotoAsync());
    }

    [Fact]
    public void Request_NeedsTextALinkOrAFile()
    {
        var link = new Uri("https://example.test/photo");

        Assert.Throws<ArgumentException>(() => new ShareRequest());
        Assert.Throws<ArgumentException>(() => new ShareRequest("  ", "Title"));
        Assert.Equal(link, new ShareRequest(link: link).Link);
        Assert.NotNull(new ShareRequest(file: new ShareFile("a.txt", "text/plain", new byte[] { 1 })).File);
    }

    [Theory]
    [InlineData(ShareResults.SharedStatus, ShareResult.Shared)]
    [InlineData(ShareResults.CancelledStatus, ShareResult.Cancelled)]
    [InlineData(ShareResults.DeclinedStatus, ShareResult.Declined)]
    [InlineData("", ShareResult.Declined)]
    [InlineData(null, ShareResult.Declined)]
    [InlineData("unknown", ShareResult.Declined)]
    public void WebStatus_MapsToTheResultOfTheContract(string? status, ShareResult expected) =>
      Assert.Equal(expected, ShareResults.FromWebStatus(status));

    [Fact]
    public void WebPhoto_CancelledOrMalformedIsNull()
    {
        Assert.Null(PhotoResults.FromDataUrl(null));
        Assert.Null(PhotoResults.FromDataUrl(""));
        Assert.Null(PhotoResults.FromDataUrl("image/png"));
        Assert.Null(PhotoResults.FromDataUrl("data:image/png,AAAA"));
        Assert.Null(PhotoResults.FromDataUrl("data:image/png;base64,not base64"));
    }

    [Fact]
    public void WebPhoto_ReadsBytesAndType()
    {
        var photo = PhotoResults.FromDataUrl("data:image/png;base64,AAEC");

        Assert.NotNull(photo);
        Assert.Equal("image/png", photo.ContentType);
        Assert.Equal(new byte[] { 0, 1, 2 }, photo.Bytes.ToArray());
    }

    [Fact]
    public async Task Share_UnsupportedPlatformDoesNotCallTheCore()
    {
        var called = false;
        IShareService share = new StatedShare(
          supported: false,
          (_, _) =>
          {
              called = true;

              return Task.FromResult(ShareResult.Shared);
          });

        Assert.Equal(ShareResult.Declined, await share.ShareAsync(new ShareRequest("text")));
        Assert.False(called);
    }

    [Fact]
    public async Task Share_UserCancellingIsAResult()
    {
        IShareService share = new StatedShare(
          supported: true,
          (_, _) => Task.FromResult(ShareResult.Cancelled));

        Assert.Equal(ShareResult.Cancelled, await share.ShareAsync(new ShareRequest("text")));
    }

    [Fact]
    public async Task Share_PlatformRefusalDoesNotThrow()
    {
        IShareService share = new StatedShare(
          supported: true,
          (_, _) => throw new InvalidOperationException("no share target"));

        Assert.Equal(ShareResult.Declined, await share.ShareAsync(new ShareRequest("text")));
    }

    [Fact]
    public async Task Share_CancelledTokenThrows()
    {
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        IShareService share = new StatedShare(
          supported: true,
          (_, _) => Task.FromResult(ShareResult.Shared));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
          () => share.ShareAsync(new ShareRequest("text"), source.Token));
    }

    [Fact]
    public async Task Photo_UserCancellingIsNull()
    {
        IPhotoService photo = new StatedPhoto(supported: true, _ => Task.FromResult<PhotoResult?>(null));

        Assert.Null(await photo.TakePhotoAsync());
    }

    [Fact]
    public async Task Photo_PlatformRefusalDoesNotThrow()
    {
        IPhotoService photo = new StatedPhoto(supported: true, _ => throw new InvalidOperationException("no share target"));

        Assert.Null(await photo.TakePhotoAsync());
    }

    [Fact]
    public async Task Photo_UnsupportedPlatformDoesNotCallTheCore()
    {
        var called = false;
        IPhotoService photo = new StatedPhoto(
          supported: false,
          _ =>
          {
              called = true;

              return Task.FromResult<PhotoResult?>(new PhotoResult(new byte[] { 1 }, "image/jpeg"));
          });

        Assert.Null(await photo.TakePhotoAsync());
        Assert.False(called);
    }

    [Fact]
    public async Task Photo_CancelledTokenThrows()
    {
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        IPhotoService photo = new StatedPhoto(
          supported: true,
          _ => Task.FromResult<PhotoResult?>(new PhotoResult(new byte[] { 1 }, "image/jpeg")));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => photo.TakePhotoAsync(source.Token));
    }

    private sealed class StatedShare(
      bool supported,
      Func<ShareRequest, CancellationToken, Task<ShareResult>> core) : ShareServiceBase
    {
        public override bool IsSupported => supported;

        protected override Task<ShareResult> ShareCoreAsync(
          ShareRequest request,
          CancellationToken cancellationToken) => core(request, cancellationToken);
    }

    private sealed class StatedPhoto(
      bool supported,
      Func<CancellationToken, Task<PhotoResult?>> core) : PhotoServiceBase
    {
        public override bool IsSupported => supported;

        protected override Task<PhotoResult?> TakePhotoCoreAsync(CancellationToken cancellationToken) =>
          core(cancellationToken);
    }
}
