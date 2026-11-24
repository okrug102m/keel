namespace Keel.Abstractions.Views;

/// <summary>
/// A view model that names its window, so the caller does not pass the title on every open.
/// </summary>
public interface IWindowTitle
{
    /// <summary>
    /// Title shown by the window; <c>null</c> leaves the window without one.
    /// </summary>
    string? Title { get; }
}
