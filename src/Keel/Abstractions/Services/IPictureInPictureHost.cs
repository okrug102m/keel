namespace Keel.Abstractions.Services;

/// <summary>
/// System picture-in-picture: the window of the application stays visible in a small system window while the
/// user works somewhere else. It is an addition to the in-application overlay, not a replacement: a corner
/// overlay works everywhere, the system mode only where the platform has it.
/// </summary>
/// <remarks>
/// The application decides what the small window shows; the host only asks the system to enter the mode and
/// reports whether it agreed. On the desktop the registered implementation is
/// <c>UnsupportedPictureInPictureHost</c>, whose <see cref="IsSupported"/> is <c>false</c>.
/// </remarks>
public interface IPictureInPictureHost
{
    /// <summary>
    /// True when the current platform and the current state of the application allow the system mode.
    /// </summary>
    bool IsSupported { get; }

    /// <summary>
    /// Asks the system to show <paramref name="viewModel"/> in the system window.
    /// </summary>
    /// <param name="viewModel">What the small window shows; the overlay service uses it to switch the view.</param>
    /// <returns><c>true</c> when the system accepted the request.</returns>
    bool TryEnter(object viewModel);

    /// <summary>
    /// Leaves the system mode; does nothing when it is not active.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
      "Naming",
      "CA1716:Identifiers should not match keywords",
      Justification = "The name is the platform term for leaving the mode, and the package is C# only.")]
    void Exit();
}
