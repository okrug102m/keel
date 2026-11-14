using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Keel.Attributes;

/// <summary>
/// Requires the member to equal another property of the same object:
/// <c>[CompareWith(nameof(Password), ErrorMessage = "Passwords do not match")]</c>. The <c>[Observable]</c>
/// generator revalidates this member when the other one changes, so a confirmation field reports its error
/// without a line of code in the setter.
/// </summary>
/// <remarks>
/// The message is a normal validation message: <c>ErrorMessage</c>, or the localized pair
/// <c>ErrorMessageResourceType</c> and <c>ErrorMessageResourceName</c> that the IDE completes through
/// <c>nameof</c>. The attribute belongs to the member that shows the error, which is why it is declared on the
/// confirmation and not on the password.
/// </remarks>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public sealed class CompareWithAttribute : ValidationAttribute
{
    /// <summary>
    /// Properties already found, per type and name: validation runs on every keystroke, so the lookup happens
    /// once. The table holds the types weakly, so a collectible assembly is collectible with its cache.
    /// </summary>
    private static readonly ConditionalWeakTable<Type, Dictionary<string, PropertyInfo?>> Cache = new();

    /// <summary>
    /// Names the property to compare with.
    /// </summary>
    /// <param name="otherProperty">Name of the other public property of the same object.</param>
    public CompareWithAttribute(string otherProperty)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(otherProperty);

        OtherProperty = otherProperty;
    }

    /// <summary>Property whose value this member has to equal.</summary>
    public string OtherProperty { get; }

    /// <inheritdoc />
    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        ArgumentNullException.ThrowIfNull(validationContext);

        var type = validationContext.ObjectType;
        var property = Find(type, OtherProperty);

        if (property is null)
        {
            // Опечатку в имени отсекает генератор; сюда попадает только тип, собранный без Keel-генератора.
            return new ValidationResult(
              $"'{OtherProperty}' is not a public property of '{type.Name}': [CompareWith] takes the name of another property.");
        }

        return Equals(value, property.GetValue(validationContext.ObjectInstance))
          ? ValidationResult.Success
          : new ValidationResult(Message(validationContext), [validationContext.MemberName ?? OtherProperty]);
    }

    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2070",
      Justification = "The other member belongs to the validated type, which is the application's own view model and is rooted by the application.")]
    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2075",
      Justification = "The other member belongs to the validated type, which is the application's own view model and is rooted by the application.")]
    private static PropertyInfo? Find(Type type, string name)
    {
        var cache = Cache.GetValue(type, static _ => new Dictionary<string, PropertyInfo?>(StringComparer.Ordinal));

        lock (cache)
        {
            if (cache.TryGetValue(name, out var cached))
            {
                return cached;
            }
        }

        var property = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);

        lock (cache)
        {
            cache[name] = property;
        }

        return property;
    }

    /// <summary>
    /// The text the user sees: the configured message, including a resource through the pair
    /// <c>ErrorMessageResourceType</c>/<c>ErrorMessageResourceName</c>, or a default that names both members.
    /// </summary>
    private string Message(ValidationContext validationContext)
    {
        // ErrorMessageString не годится как признак: у него есть значение по умолчанию от DataAnnotations,
        // и без своего сообщения пользователь увидел бы «The field ... is invalid» вместо имён пары.
        var configured = ErrorMessage is { Length: > 0 } || ErrorMessageResourceName is { Length: > 0 };

        return configured
          ? FormatErrorMessage(validationContext.DisplayName)
          : $"'{validationContext.DisplayName}' must match '{OtherProperty}'.";
    }
}
