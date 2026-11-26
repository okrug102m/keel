using System.Collections;
using System.Collections.Immutable;

namespace Keel.Generators.Infrastructure;

/// <summary>
/// An <see cref="ImmutableArray{T}"/> that compares by its items. The array type itself compares by the instance,
/// so a model that keeps a collection in an array never equals the model of the next compilation: the pipeline
/// treats every compilation as a change and runs the emitters again, even when nothing has changed.
/// </summary>
/// <remarks>
/// The file is compiled into both generator assemblies: <c>Keel.Avalonia.Generators</c> links it, so there is one
/// implementation instead of a copy per generator. The type is internal — no consumer sees it.
/// </remarks>
/// <typeparam name="T">The item type; its own equality decides whether two arrays are equal.</typeparam>
internal readonly struct EquatableArray<T> : IEquatable<EquatableArray<T>>, IReadOnlyList<T>
{
    private readonly ImmutableArray<T> _items;

    public EquatableArray(ImmutableArray<T> items) => _items = items;

    /// <summary>An empty array. The default value of the struct is the same array, so a missing collection costs nothing.</summary>
    public static EquatableArray<T> Empty => default;

    public static implicit operator EquatableArray<T>(ImmutableArray<T> items) => new(items);

    public int Count => Items.Length;

    public T this[int index] => Items[index];

    private ImmutableArray<T> Items => _items.IsDefault ? ImmutableArray<T>.Empty : _items;

    public ImmutableArray<T> ToImmutableArray() => Items;

    public T[] ToArray() => [.. Items];

    public bool Equals(EquatableArray<T> other)
    {
        var left = Items;
        var right = other.Items;

        if (left.Length != right.Length)
        {
            return false;
        }

        var comparer = EqualityComparer<T>.Default;

        for (var index = 0; index < left.Length; index++)
        {
            if (!comparer.Equals(left[index], right[index]))
            {
                return false;
            }
        }

        return true;
    }

    public override bool Equals(object? obj) => obj is EquatableArray<T> other && Equals(other);

    public override int GetHashCode()
    {
        var comparer = EqualityComparer<T>.Default;
        var hash = 0;

        foreach (var item in Items)
        {
            hash = unchecked((hash * 31) + (item is null ? 0 : comparer.GetHashCode(item)));
        }

        return hash;
    }

    public ImmutableArray<T>.Enumerator GetEnumerator() => Items.GetEnumerator();

    IEnumerator<T> IEnumerable<T>.GetEnumerator() => ((IEnumerable<T>)Items).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)Items).GetEnumerator();

    public static bool operator ==(EquatableArray<T> left, EquatableArray<T> right) => left.Equals(right);

    public static bool operator !=(EquatableArray<T> left, EquatableArray<T> right) => !left.Equals(right);
}

/// <summary>
/// Creation without naming the item type, mirroring <see cref="ImmutableArray"/>: the models are built from lists
/// whose type the compiler already knows.
/// </summary>
internal static class EquatableArray
{
    public static EquatableArray<T> Create<T>(IEnumerable<T> items)
    {
        return items is ImmutableArray<T> array ? new EquatableArray<T>(array) : new EquatableArray<T>([.. items]);
    }
}
