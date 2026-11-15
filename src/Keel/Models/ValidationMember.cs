namespace Keel.Models;

/// <summary>
/// One member of a validation plan: the name the errors are reported under and a way to read the value without
/// reflection.
/// </summary>
/// <remarks>
/// The generator builds the plan of a view model at compile time and overrides
/// <see cref="ValidatableBase.ValidationMembers"/> with it, so a trimmed or NativeAOT application validates a
/// whole form without touching reflection at all. A type the generator did not see keeps the reflected plan of
/// the base class, which is why the type is public: an application can write a plan of its own.
/// </remarks>
public readonly struct ValidationMember
{
    private readonly Func<ValidatableBase, object?> _read;

    /// <summary>Creates a member of the plan.</summary>
    /// <param name="name">Name the errors of this member are reported under.</param>
    /// <param name="read">Reads the value of the member from the validated object.</param>
    public ValidationMember(string name, Func<ValidatableBase, object?> read)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(read);

        Name = name;
        _read = read;
    }

    /// <summary>Name the errors of this member are reported under; the same name the setter validates with.</summary>
    public string Name { get; }

    /// <summary>Reads the value of this member from <paramref name="owner"/>.</summary>
    /// <param name="owner">Object being validated.</param>
    /// <returns>The current value, boxed when it is a value type.</returns>
    public object? Read(ValidatableBase owner) => _read(owner);
}
