using System.Collections;
using System.Collections.Immutable;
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
    private static readonly ConditionalWeakTable<Type, ValidationMember[]> ReflectedMembers = new();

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

        // A member of the plan carries its attributes, so checking one value costs no reflection at all; a member
        // outside the plan — a computed one, a name from outside — still goes through DataAnnotations' lookup.
        var valid = RulesFor(propertyName) is { } rules
          ? Validator.TryValidateValue(value, context, results, rules)
          : Validator.TryValidateProperty(value, context, results);

        if (valid && results.Count == 0)
        {
            RemoveErrors(propertyName);
            return;
        }

        var messages = results
          .Select(result => result.ErrorMessage ?? KeelResources.FieldInvalid(propertyName))
          .ToArray();

        SetErrors(propertyName, messages);
    }

    /// <summary>
    /// Members <see cref="ValidateAllProperties"/> validates, in the order they are read.
    /// </summary>
    /// <remarks>
    /// The generator of the assembly overrides this with a plan written at compile time; a type it did not see —
    /// a test double, a view model of a library compiled without Keel — gets the annotated properties, reflected
    /// once per type and cached.
    /// </remarks>
    protected virtual IReadOnlyList<ValidationMember> ValidationMembers =>
      ReflectedMembers.GetValue(GetType(), static type => AnnotatedMembers(type));

    /// <inheritdoc />
    public void ValidateAllProperties()
    {
        foreach (var member in ValidationMembers)
        {
            ValidateProperty(member.Read(this), member.Name);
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
    private static ValidationMember[] AnnotatedMembers(Type type)
    {
        return
        [
          .. type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(property => property.GetIndexParameters().Length == 0 && HasValidationAttribute(property))
            .Select(property => new ValidationMember(
              property.Name,
              property.GetValue,
              [.. property.GetCustomAttributes<ValidationAttribute>(inherit: true)])),
        ];
    }

    private ImmutableArray<ValidationAttribute>? RulesFor(string propertyName)
    {
        foreach (var member in ValidationMembers)
        {
            if (string.Equals(member.Name, propertyName, StringComparison.Ordinal))
            {
                return member.Rules;
            }
        }

        return null;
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
