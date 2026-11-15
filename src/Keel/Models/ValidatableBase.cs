using System.Collections;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using Keel.Abstractions;
using Keel.Localization;

namespace Keel.Models;

/// <summary>
/// <see cref="BindableBase"/> with <see cref="INotifyDataErrorInfo"/> over
/// <see cref="System.ComponentModel.DataAnnotations"/> attributes: mark a property with <c>[Required]</c>,
/// <c>[Range]</c>, <c>[RegularExpression]</c> and the generated setter reports the errors.
/// </summary>
/// <example>
/// <code>
/// public partial class OrderViewModel : ValidatableBase
/// {
///     [Observable]
///     [Required]
///     [StringLength(20, MinimumLength = 3)]
///     public partial string? Number { get; set; }
/// }
/// </code>
/// </example>
public abstract class ValidatableBase : BindableBase, INotifyDataErrorInfo, IValidatable
{
    // The annotated properties of a type never change, so the reflection runs once per type instead of
    // once per validation of the whole object.
    private static readonly ConditionalWeakTable<Type, PropertyInfo[]> ValidatedProperties = new();

    private readonly Dictionary<string, string[]> _errors = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    /// <inheritdoc />
    public bool HasErrors => _errors.Count > 0;

    /// <inheritdoc />
    public IEnumerable GetErrors(string? propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
        {
            return _errors.Values.SelectMany(messages => messages).ToArray();
        }

        return _errors.TryGetValue(propertyName, out var messages) ? messages : Array.Empty<string>();
    }

    /// <inheritdoc />
    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2026",
      Justification = "DataAnnotations validation reflects over the validated type; a view model is rooted by the application.")]
    public void ValidateProperty(object? value, string propertyName)
    {
        ArgumentException.ThrowIfNullOrEmpty(propertyName);

        List<ValidationResult> results = [];
        var context = new ValidationContext(this) { MemberName = propertyName };

        if (Validator.TryValidateProperty(value, context, results) && results.Count == 0)
        {
            RemoveErrors(propertyName);
            return;
        }

        var messages = results
          .Select(result => result.ErrorMessage ?? KeelResources.FieldInvalid(propertyName))
          .ToArray();

        SetErrors(propertyName, messages);
    }

    /// <inheritdoc />
    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2075",
      Justification = "The properties of the validated type are reflected over on purpose; the type is the application's own view model.")]
    public void ValidateAllProperties()
    {
        foreach (var property in ValidatedProperties.GetValue(GetType(), static type => AnnotatedProperties(type)))
        {
            ValidateProperty(property.GetValue(this), property.Name);
        }
    }

    /// <summary>
    /// Drops every error, for example after the object was reset.
    /// </summary>
    public void ClearErrors()
    {
        foreach (var propertyName in _errors.Keys.ToArray())
        {
            RemoveErrors(propertyName);
        }
    }

    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2070",
      Justification = "The properties of the validated type are reflected over on purpose; the type is the application's own view model.")]
    private static PropertyInfo[] AnnotatedProperties(Type type)
    {
        return
        [
          .. type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.GetIndexParameters().Length == 0 && HasValidationAttribute(property)),
        ];
    }

    private static bool HasValidationAttribute(PropertyInfo property)
    {
        return property.GetCustomAttributes(inherit: true).Any(attribute => attribute is ValidationAttribute);
    }

    private void SetErrors(string propertyName, string[] messages)
    {
        var changed = !_errors.TryGetValue(propertyName, out var existing)
          || !existing.SequenceEqual(messages, StringComparer.Ordinal);

        _errors[propertyName] = messages;

        if (changed)
        {
            OnErrorsChanged(propertyName);
        }
    }

    private void RemoveErrors(string propertyName)
    {
        if (!_errors.Remove(propertyName))
        {
            return;
        }

        OnErrorsChanged(propertyName);
    }

    private void OnErrorsChanged(string propertyName)
    {
        ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(propertyName));
        OnPropertyChanged(nameof(HasErrors));
    }
}
