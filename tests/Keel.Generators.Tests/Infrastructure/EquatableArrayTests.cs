using System.Collections.Immutable;
using Xunit;

namespace Keel.Generators.Tests;

/// <summary>
/// The equality type the generator models are built on: two arrays of the same items have to be equal, otherwise
/// the pipeline sees a new model on every compilation and runs the emitters again.
/// </summary>
public class EquatableArrayTests
{
    [Fact]
    public void SameItems_AreEqual()
    {
        var left = EquatableArray.Create(new[] { "a", "b" });
        var right = EquatableArray.Create(new List<string> { "a", "b" });

        Assert.Equal(left, right);
        Assert.Equal(left.GetHashCode(), right.GetHashCode());
        Assert.True(left == right);
        Assert.False(left != right);
    }

    [Fact]
    public void DifferentItems_OrTheirOrder_AreNotEqual()
    {
        Assert.NotEqual(EquatableArray.Create(new[] { "a", "b" }), EquatableArray.Create(new[] { "a" }));
        Assert.NotEqual(EquatableArray.Create(new[] { "a", "b" }), EquatableArray.Create(new[] { "b", "a" }));
        Assert.NotEqual(EquatableArray.Create(new[] { "a" }), EquatableArray.Create(new[] { "b" }));
    }

    [Fact]
    public void Default_IsEmpty()
    {
        var empty = default(EquatableArray<string>);

        Assert.Empty(empty);
        Assert.Equal(EquatableArray<string>.Empty, empty);
        Assert.Equal(EquatableArray.Create(ImmutableArray<string>.Empty), empty);
        Assert.Empty(empty.ToImmutableArray());
        Assert.Empty(empty.ToArray());
    }

    [Fact]
    public void Items_KeepTheirOrder()
    {
        var array = EquatableArray.Create(new[] { "first", "second" });

        Assert.Equal(2, array.Count);
        Assert.Equal("first", array[0]);
        Assert.Equal(new[] { "first", "second" }, array.ToArray());
        Assert.Equal("first,second", string.Join(",", array));
    }

    [Fact]
    public void ImmutableArray_IsConvertedImplicitly()
    {
        ImmutableArray<int> items = [1, 2, 3];

        EquatableArray<int> array = items;

        Assert.Equal(3, array.Count);
        Assert.Equal(items, array.ToImmutableArray());
    }

    [Fact]
    public void ModelWithAnArray_ComparesByItsItems()
    {
        Assert.Equal(new Holder(EquatableArray.Create(new[] { "x" })), new Holder(EquatableArray.Create(new[] { "x" })));
        Assert.NotEqual(new Holder(EquatableArray.Create(new[] { "x" })), new Holder(EquatableArray.Create(new[] { "y" })));
    }

    private sealed record Holder(EquatableArray<string> Items);
}
