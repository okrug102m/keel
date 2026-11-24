
namespace Keel.Services.PictureInPicture;

/// <summary>
/// <see cref="Keel.Abstractions.Services.IPictureInPictureHost"/> of a platform without the system mode: the desktop. The application
/// keeps using the in-application overlay in a corner, which is the same screen and the same view model.
/// </summary>
public sealed class UnsupportedPictureInPictureHost : IPictureInPictureHost, IKeelDefault
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public bool TryEnter(object viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        return false;
    }

    /// <inheritdoc />
    public void Exit()
    {
    }
}
