namespace Keel.Abstractions.Services;

/// <summary>
/// The chain a system back request walks: the overlay on top first, then the screen stack of the current
/// screen — the nested one before the one that owns it.
/// </summary>
/// <remarks>
/// The platform package calls <see cref="GoBack"/> when the system asks for a back navigation and lets its own
/// behaviour run when it returns <c>false</c>. That keeps a single order for the hardware button of a phone,
/// the back gesture and the back button of a mouse.
/// </remarks>
public interface IBackRouter
{
    /// <summary>
    /// Closes one step: the top overlay, or one screen of the innermost stack.
    /// </summary>
    /// <returns><c>true</c> when something was closed; <c>false</c> when there was nothing to go back to.</returns>
    bool GoBack();
}
