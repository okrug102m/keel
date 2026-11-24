using System.Diagnostics.CodeAnalysis;


namespace Keel.Abstractions.Views;

/// <summary>
/// Dialogs of an application: the text a menu entry or a keyboard shortcut names and the dialog behind it.
/// </summary>
/// <remarks>
/// The registration generator writes the table of the assembly from <c>[Dialog]</c> attributes, so
/// <c>IDialogService.ShowAsync("confirm-discard")</c> finds the dialog without a scan or a hand-written map. The
/// result comes back as <c>object?</c>: the caller that names a dialog by text cannot name its result type, and
/// the caller that can use the generic <c>ShowAsync&lt;TDialog, TResult&gt;</c>.
/// </remarks>
public interface IDialogTable
{
    /// <summary>Finds the dialog registered under <paramref name="route"/>.</summary>
    /// <param name="route">Route text, compared exactly.</param>
    /// <param name="dialogType">Dialog behind the route, valid only when the method returns <c>true</c>.</param>
    /// <returns><c>true</c> when the route is known.</returns>
    bool TryResolve(
      string route,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type dialogType);
}
