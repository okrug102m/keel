namespace Keel.Attributes;

/// <summary>
/// Names a dialog for a caller that knows it by text: <c>[Dialog("confirm-discard")]</c> lets a menu entry, a
/// shortcut or a restored session open the dialog without naming its type, and the result comes back as
/// <c>object?</c>.
/// </summary>
/// <remarks>
/// The dialog has to derive from <c>DialogViewModel&lt;TResult&gt;</c>, which is what carries the result; a
/// small dialog that takes no result still names one, so the caller reads what the user answered instead of
/// polling a shared field.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class DialogAttribute : Attribute
{
    /// <summary>Names the dialog.</summary>
    /// <param name="route">Text the caller asks for, for example <c>confirm-discard</c>.</param>
    public DialogAttribute(string route)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);

        Route = route;
    }

    /// <summary>Text the caller asks for.</summary>
    public string Route { get; }
}
