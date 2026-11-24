using AVFoundation;
using AVKit;
using Keel.Abstractions.Services;


namespace Keel.Services.PictureInPicture;

/// <summary>
/// <see cref="IPictureInPictureHost"/> for iOS: drives <see cref="AVPictureInPictureController"/> over the
/// video surface of the call.
/// </summary>
/// <remarks>
/// The system window needs a video layer, so only a video call can enter the mode: without a player the host
/// reports <c>false</c> and the application keeps the in-application overlay in a corner, which works for audio
/// as well. The layer is resolved on demand, so the call view can create its player after the host is built.
/// </remarks>
public sealed class IosPictureInPictureHost : IPictureInPictureHost, IDisposable, IKeelDefault
{
    private readonly Func<AVPlayerLayer?> _layer;
    private AVPictureInPictureControllerContentSource? _source;
    private AVPictureInPictureController? _controller;

    /// <summary>
    /// Creates the host over the video surface of the call.
    /// </summary>
    /// <param name="layer">Returns the player layer of the call, or <c>null</c> when there is no video.</param>
    public IosPictureInPictureHost(Func<AVPlayerLayer?> layer)
    {
        ArgumentNullException.ThrowIfNull(layer);

        _layer = layer;
    }

    /// <inheritdoc />
    public bool IsSupported
    {
        get
        {
            return OperatingSystem.IsIOSVersionAtLeast(15)
              && AVPictureInPictureController.IsPictureInPictureSupported;
        }
    }

    /// <inheritdoc />
    public bool TryEnter(object viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        if (!IsSupported || _layer() is not { Player: not null } layer)
        {
            return false;
        }

        _controller ??= CreateController(layer);

        if (_controller is not { PictureInPicturePossible: true })
        {
            return false;
        }

        _controller.StartPictureInPicture();

        return true;
    }

    /// <inheritdoc />
    public void Exit()
    {
        _controller?.StopPictureInPicture();
    }

    private AVPictureInPictureController CreateController(AVPlayerLayer layer)
    {
        // The content source is held together with the controller: the controller does not own it itself.
        _source = new AVPictureInPictureControllerContentSource(layer);

        return new AVPictureInPictureController(_source);
    }

    /// <summary>
    /// Releases the controller and the content source; the container calls it when the application stops.
    /// </summary>
    public void Dispose()
    {
        _controller?.Dispose();
        _source?.Dispose();
        _controller = null;
        _source = null;
    }
}
