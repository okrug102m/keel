

namespace Keel.Abstractions.Models;

/// <summary>
/// Object that can validate a single property or all of them. The <c>[Observable]</c> generator calls
/// <see cref="ValidateProperty"/> after every assignment, so a class deriving from
/// <see cref="Keel.Models.Validation.ValidatableBase"/> gets errors without writing a setter by hand.
/// </summary>
public interface IValidatable
{
    /// <summary>
    /// Validates <paramref name="value"/> against the data annotations of <paramref name="propertyName"/> and
    /// updates the errors reported through <see cref="System.ComponentModel.INotifyDataErrorInfo"/>.
    /// </summary>
    void ValidateProperty(object? value, string propertyName);

    /// <summary>
    /// Validates every public property that carries a validation attribute.
    /// </summary>
    void ValidateAllProperties();
}
