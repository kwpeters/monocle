//
// At least a portion of the code below was created using AI tool Claude Code.
//

using System.Runtime.CompilerServices;

namespace FnUtil.Tests;


public sealed record class Apple
{
    public required int Count { get; init; }
}


public sealed record class Pear
{
    public required int Count { get; init; }
}


[Union]
public sealed class Fruit : UnionBase
{
    public Fruit(Apple value) : base(value) { }
    public Fruit(Pear value) : base(value) { }


    public string
    Describe() => this switch {
        Apple apple => $"{apple.Count} apples",
        Pear pear => $"{pear.Count} pears",
    };
}


// Has the same cases as Fruit, to show that two union types never compare equal.
[Union]
public sealed class Snack : UnionBase
{
    public Snack(Apple value) : base(value) { }
    public Snack(Pear value) : base(value) { }
}


public class UnionBaseTests
{
    //
    // ══════════════════════════════════════════════════════════════════════
    // ── Construction ─────────────────────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Fact]
    public void Constructor_WhenGivenNull_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new Fruit((Apple)null!));
    }


    [Fact]
    public void Constructor_WhenGivenCase_ConvertsImplicitly()
    {
        Fruit fruit = new Apple { Count = 2 };

        Assert.Equal("2 apples", fruit.Describe());
    }

    //
    // ══════════════════════════════════════════════════════════════════════
    // ── Value ────────────────────────────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Fact]
    public void Value_WhenRead_ReturnsThePayload()
    {
        Apple apple = new() { Count = 2 };
        Fruit fruit = apple;

        Assert.Same(apple, fruit.Value);
        Assert.Same(apple, ((IUnion)fruit).Value);
    }

    //
    // ══════════════════════════════════════════════════════════════════════
    // ── Equals and GetHashCode ───────────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Fact]
    public void Equals_WhenPayloadsAreEqual_IsTrueAndHashesAlike()
    {
        Fruit first = new Apple { Count = 2 };
        Fruit second = new Apple { Count = 2 };

        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
    }


    [Fact]
    public void Equals_WhenPayloadsDiffer_IsFalse()
    {
        Fruit first = new Apple { Count = 2 };
        Fruit second = new Apple { Count = 3 };

        Assert.NotEqual(first, second);
    }


    [Fact]
    public void Equals_WhenCasesDifferButContentsLookAlike_IsFalse()
    {
        Fruit apple = new Apple { Count = 2 };
        Fruit pear = new Pear { Count = 2 };

        Assert.NotEqual(apple, pear);
    }


    [Fact]
    public void Equals_WhenUnionTypesDifferButPayloadsAreEqual_IsFalse()
    {
        Fruit fruit = new Apple { Count = 2 };
        Snack snack = new Apple { Count = 2 };

        Assert.False(fruit.Equals(snack));
    }


    [Fact]
    public void Equals_WhenGivenNullOrAnotherType_IsFalse()
    {
        Fruit fruit = new Apple { Count = 2 };

#pragma warning disable CA1508 // Equals(null) is the case under test
        Assert.False(fruit.Equals(null));
#pragma warning restore CA1508
        Assert.False(fruit.Equals(new Apple { Count = 2 }));
    }

    //
    // ══════════════════════════════════════════════════════════════════════
    // ── ToString ─────────────────────────────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    //

    [Fact]
    public void ToString_WhenCalled_ShowsThePayload()
    {
        Fruit fruit = new Apple { Count = 2 };

        Assert.Equal(new Apple { Count = 2 }.ToString(), fruit.ToString());
    }
}
