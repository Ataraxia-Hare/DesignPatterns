using DesignPatterns.Pool;

namespace DesignPatterns.Tests.Pool;

/// <summary>Tests the static pool lifecycle and isolation between closed types.</summary>
public class PooledObjectTests
{
    /// <summary>Starts each test with empty caches.</summary>
    public PooledObjectTests()
    {
        Item.Clear();
        OtherItem.Clear();
    }

    /// <summary>A cache miss preserves constructor state.</summary>
    [Fact]
    public void Rent_CreatesWithoutReset()
    {
        var item = Item.Rent();
        Assert.NotNull(item);
        Assert.Equal(42, item.Value);
    }

    /// <summary>Reset finishes during return, not on the next rent.</summary>
    [Fact]
    public void Return_ResetsBeforeReuse()
    {
        var item = Item.Rent();
        var resets = 0;
        item.OnReset = () => resets++;
        Item.Return(item);
        Assert.Equal(1, resets);
        var next = Item.Rent();
        Assert.Same(item, next);
        Assert.Equal(0, next.Value);
    }

    /// <summary>Null does not disturb cached items.</summary>
    [Fact]
    public void Return_IgnoresNull()
    {
        var item = Item.Rent();
        Item.Return(item);
        Item.Return(null);
        Assert.Same(item, Item.Rent());
    }

    /// <summary>A failed reset propagates and prevents reuse.</summary>
    [Fact]
    public void Return_DiscardsFailedReset()
    {
        var item = Item.Rent();
        item.OnReset = () => throw new InvalidOperationException();
        Assert.Throws<InvalidOperationException>(() => Item.Return(item));
        Assert.NotSame(item, Item.Rent());
    }

    /// <summary>Only the first batch up to the default capacity is retained.</summary>
    [Fact]
    public void Return_RespectsDefaultCapacity()
    {
        var capacity = new ObjectPool<Item>(() => new Item()).MaxCapacity;
        var items = new Item[capacity];
        for (var i = 0; i < capacity; i++)
        {
            items[i] = Item.Rent();
        }

        var overflow = Item.Rent();
        var reset = false;
        overflow.OnReset = () => reset = true;
        foreach (var item in items)
        {
            Item.Return(item);
        }

        Item.Return(overflow);
        Assert.True(reset);
        var expected = new HashSet<Item>(items);
        for (var i = 0; i < capacity; i++)
        {
            Assert.True(expected.Remove(Item.Rent()));
        }

        Assert.NotSame(overflow, Item.Rent());
    }

    /// <summary>Clearing one type drops its idle objects but preserves the other type's cache.</summary>
    [Fact]
    public void Clear_IsIsolatedByType()
    {
        var item = Item.Rent();
        var other = OtherItem.Rent();
        Item.Return(item);
        OtherItem.Return(other);
        Item.Clear();
        Assert.NotSame(item, Item.Rent());
        Assert.Same(other, OtherItem.Rent());
    }

    /// <summary>Outstanding objects remain usable and eligible for later return.</summary>
    [Fact]
    public void Clear_PreservesBorrow()
    {
        var item = Item.Rent();
        item.Value = 100;
        Item.Clear();
        Assert.Equal(100, item.Value);
        Item.Return(item);
        Assert.Same(item, Item.Rent());
    }

    /// <summary>Clearing during reset invalidates that pending return.</summary>
    [Fact]
    public void Clear_DuringResetPreventsCaching()
    {
        var item = Item.Rent();
        item.OnReset = Item.Clear;
        Item.Return(item);
        Assert.NotSame(item, Item.Rent());
    }

    /// <summary>Parallel borrowers retain exclusive access and return the entire batch intact.</summary>
    [Fact]
    public void RentAndReturn_ConcurrentOperationsPreserveInstances()
    {
        var batch = new Item[16];
        var expected = new HashSet<Item>();
        for (var i = 0; i < batch.Length; i++)
        {
            batch[i] = Item.Rent();
            expected.Add(batch[i]);
        }

        Parallel.For(0, batch.Length, i => Item.Return(batch[i]));
        var options = new ParallelOptions { MaxDegreeOfParallelism = batch.Length };
        Parallel.For(0, 1000, options, i =>
        {
            var item = Item.Rent();
            Assert.Equal(0, item.Value);
            item.Value = i + 1;
            Item.Return(item);
        });
        Parallel.For(0, batch.Length, i => batch[i] = Item.Rent());
        foreach (var item in batch)
        {
            Assert.True(expected.Remove(item));
            Assert.Equal(0, item.Value);
        }
    }

    private sealed class Item : PooledObject<Item>
    {
        public int Value { get; set; } = 42;
        public Action? OnReset { get; set; }

        public override void Reset()
        {
            OnReset?.Invoke();
            OnReset = null;
            Value = 0;
        }
    }

    private sealed class OtherItem : PooledObject<OtherItem>
    {
        public override void Reset() { }
    }
}
