
using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;


namespace Keel.Models.Validation;

/// <summary>
/// One member of a validation plan: the name the errors are reported under, a way to read the value and the
/// attributes that judge it.
/// </summary>
/// <remarks>
/// <para>
/// The generator builds the plan of a view model at compile time — the attributes are constructed by the
/// generated code — and overrides <see cref="Keel.Models.Validation.ValidatableBase.ValidationMembers"/> with it, so a trimmed or
/// NativeAOT application validates a field without reflecting at all. A type the generator did not see keeps
/// the reflected plan of the base class, which is why the type is public: an application can write a plan of
/// its own.
/// </para>
/// <para>
/// The rules travel with the member because the setter validates one value at a time: with them the check is
/// <c>Validator.TryValidateValue</c>, without them it has to look the attribute up on the type again.
/// </para>
/// </remarks>
public readonly struct ValidationMember
{
    private readonly Func<ValidatableBase, object?> _read;

    /// <summary>Creates a member without rules: the value is valid by definition.</summary>
    /// <param name="name">Name the errors of this member are reported under.</param>
    /// <param name="read">Reads the value of the member from the validated object.</param>
    public ValidationMember(string name, Func<ValidatableBase, object?> read)
      : this(name, read, ImmutableArray<ValidationAttribute>.Empty)
    {
    }

    /// <summary>Creates a member with the attributes that judge it.</summary>
    /// <param name="name">Name the errors of this member are reported under.</param>
    /// <param name="read">Reads the value of the member from the validated object.</param>
    /// <param name="rules">Attributes that judge the value, in the order they are checked.</param>
    public ValidationMember(
      string name,
      Func<ValidatableBase, object?> read,
      ImmutableArray<ValidationAttribute> rules)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(read);

        Name = name;
        _read = read;
        Rules = rules.IsDefault ? ImmutableArray<ValidationAttribute>.Empty : rules;
    }

    /// <summary>Name the errors of this member are reported under; the same name the setter validates with.</summary>
    public string Name { get; }

    /// <summary>Attributes that judge the value; empty when the member has none.</summary>
    public ImmutableArray<ValidationAttribute> Rules { get; }

    /// <summary>Reads the value of this member from <paramref name="owner"/>.</summary>
    /// <param name="owner">Object being validated.</param>
    /// <returns>The current value, boxed when it is a value type.</returns>
    public object? Read(ValidatableBase owner) => _read(owner);
}
