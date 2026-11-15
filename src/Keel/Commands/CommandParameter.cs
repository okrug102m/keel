using System.Globalization;
using Keel.Diagnostics;

namespace Keel.Commands;

/// <summary>
/// Turns the weakly typed <see cref="System.Windows.Input.ICommand"/> parameter into the requested type.
/// </summary>
internal static class CommandParameter
{
    /// <summary>
    /// Returns the parameter as <typeparamref name="T"/>; <c>null</c> becomes <c>default</c> when
    /// <typeparamref name="T"/> accepts it, and a wrong type is an error rather than a silent cast.
    /// </summary>
    public static T? Cast<T>(object? parameter)
    {
        if (parameter is T typed)
        {
            return typed;
        }

        if (parameter is null && default(T?) is null)
        {
            return default;
        }

        throw new ArgumentException(
          string.Format(CultureInfo.InvariantCulture, ErrorMessages.WrongCommandParameter, typeof(T)),
          nameof(parameter));
    }
}
