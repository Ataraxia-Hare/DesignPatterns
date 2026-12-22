using System.Buffers;
using DesignPatterns.Pool.Buffers;

namespace DesignPatterns.Tests.Pool.Buffers;

/// <summary>Sequence, lifetime, and rental contracts for pooled arrays.</summary>
public class PooledArrayTests
{
    /// <summary>Empty operations neither rent storage nor manufacture elements.</summary>
    [Fact]
    public void Empty_StaysUnallocated()
    {
        using var initial = new PooledArray<int>();
        Assert.Equal(0, initial.Capacity);
        var pool = new TrackingPool<int>();
        using var values = new PooledArray<int>(pool: pool);
        values.EnsureCapacity(0);
        values.AddRange(Array.Empty<int>());
        values.AddRange(ReadOnlySpan<int>.Empty);
        values.RemoveAll(new[] { 1 });
        values.Clear();
        values.TrimExcess();
        Assert.False(values.Remove(1));
        Assert.False(values.TryPop(out int item));
        Assert.Equal(0, item);
        Assert.Throws<InvalidOperationException>(() => values.Pop());
        Assert.Throws<ArgumentNullException>(() => values.AddRange(null!));
        Assert.True(values.Span.IsEmpty);
        Assert.True(values.ReadOnlySpan.IsEmpty);
        Assert.Equal(0, values.Count);
        Assert.Equal(0, pool.Rents);
    }

    /// <summary>Oversized rentals expose only initialized elements and support writable borrows.</summary>
    [Fact]
    public void Views_RespectLogicalBounds()
    {
        var pool = new TrackingPool<int> { Extra = 16 };
        using var values = new PooledArray<int>(3, pool: pool);
        Assert.Equal(3, values.Capacity);
        values.Add(7);
        values.AddRange(new[] { 2, 3 });
        values[0] = 1;
        values.Span[1] = 5;
        Assert.Equal(3, values.Span.Length);
        Assert.Equal(new[] { 1, 5, 3 }, values.ReadOnlySpan.ToArray());
        Assert.False(values.Contains(0));
        Assert.Equal(-1, values.IndexOf(0));
        foreach (int index in new[] { -1, values.Count })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => { _ = values[index]; });
            Assert.Throws<ArgumentOutOfRangeException>(() => values.RemoveAt(index));
        }
        values.Add(4);
        Assert.True(values.Capacity >= 4);
        Assert.Equal(1, pool.Rents);
    }

    /// <summary>First-match removal, stable filtering, and stack operations support nulls and duplicates.</summary>
    [Fact]
    public void Removal_PreservesSurvivors()
    {
        using var values = new PooledArray<string?>();
        values.AddRange(new string?[] { "a", null, "a", "b", "c", null, "c", "d" });
        Assert.True(values.Contains(null));
        Assert.Equal(0, values.IndexOf("a"));
        Assert.True(values.Remove("a"));
        Assert.Null(values[0]);
        Assert.False(values.Remove("missing"));
        values.RemoveAt(1);
        values.RemoveAll(new string?[] { null, "c", "c" });
        Assert.Equal(new[] { "b", "d" }, values.ReadOnlySpan.ToArray());
        Assert.Equal("d", values.Pop());
        Assert.True(values.TryPop(out var item));
        Assert.Equal("b", item);
        Assert.False(values.TryPop(out item));
        Assert.Null(item);
    }

    /// <summary>Appends consume the original view before a clearing return invalidates it.</summary>
    [Theory]
    [InlineData(3)]
    [InlineData(12)]
    public void AddRange_SupportsSelfAndSlices(int capacity)
    {
        var pool = new TrackingPool<int>();
        using var values = new PooledArray<int>(capacity, true, pool);
        values.AddRange(new[] { 1, 2, 3 });
        values.AddRange(values.ReadOnlySpan);
        values.AddRange(values.Span.Slice(1, 3));
        Assert.Equal(new[] { 1, 2, 3, 1, 2, 3, 2, 3, 1 }, values.Span.ToArray());
        Assert.All(pool.Returns, clear => Assert.True(clear));
        Assert.Single(pool.Active);
    }

    /// <summary>Aliased removal keys remain stable while survivors overwrite their original positions.</summary>
    [Fact]
    public void RemoveAll_SnapshotsOverlappingKeys()
    {
        var pool = new TrackingPool<int>();
        using var values = new PooledArray<int>(pool: pool);
        values.AddRange(new[] { 1, 2, 3, 4, 1, 2, 5 });
        values.RemoveAll(values.ReadOnlySpan.Slice(0, 2));
        Assert.Equal(new[] { 3, 4, 5 }, values.Span.ToArray());
        Assert.Single(pool.Active);
    }

    /// <summary>Growth is geometric and explicit trimming preserves contents or releases empty storage.</summary>
    [Fact]
    public void Capacity_GrowsAndTrims()
    {
        var pool = new TrackingPool<int>();
        using var values = new PooledArray<int>(pool: pool);
        for (int i = 0; i < 1000; i++)
            values.Add(i);
        Assert.InRange(pool.Rents, 1, 12);
        values.EnsureCapacity(65536);
        int capacity = values.Capacity;
        Assert.True(capacity >= 65536);
        values.EnsureCapacity(5);
        Assert.Equal(999, values.Pop());
        Assert.Equal(capacity, values.Capacity);
        values.TrimExcess();
        Assert.Equal(999, values.Capacity);
        for (int i = 0; i < 999; i++)
            Assert.Equal(i, values[i]);
        values.Clear();
        Assert.Equal(999, values.Capacity);
        Assert.Single(pool.Active);
        values.TrimExcess();
        Assert.Empty(pool.Active);
        Assert.Equal(0, values.Capacity);
        values.Add(42);
        Assert.Equal(42, values.Pop());
    }

    /// <summary>Impossible capacities are rejected before requesting memory.</summary>
    [Theory]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public void InvalidCapacity_DoesNotRent(int capacity)
    {
        var pool = new TrackingPool<int> { RejectRent = true };
        Assert.Throws<ArgumentOutOfRangeException>(() => new PooledArray<int>(capacity, pool: pool));
        using var values = new PooledArray<int>(pool: pool);
        Assert.Throws<ArgumentOutOfRangeException>(() => values.EnsureCapacity(capacity));
        Assert.Equal(0, pool.Rents);
    }

    /// <summary>Both failed rental and failed transfer leave the original usable and owned.</summary>
    [Fact]
    public void Resize_FailurePreservesOwnership()
    {
        var pool = new TrackingPool<int>();
        using var values = new PooledArray<int>(2, pool: pool);
        values.AddRange(new[] { 7, 8 });
        var original = Assert.Single(pool.Active);
        pool.RejectRent = true;
        Assert.Throws<InvalidOperationException>(() => values.Add(9));
        pool.RejectRent = false;
        pool.Extra = -1;
        Assert.Throws<ArgumentOutOfRangeException>(() => values.EnsureCapacity(100));
        Assert.Same(original, Assert.Single(pool.Active));
        Assert.Equal(2, values.Capacity);
        Assert.Equal(new[] { 7, 8 }, values.Span.ToArray());
        pool.Extra = 0;
        values.Add(9);
        values.Dispose();
        Assert.Empty(pool.Active);
    }

    /// <summary>Vacated slots in structs containing references are reset independently of return policy.</summary>
    [Fact]
    public void Removal_ClearsEmbeddedReferences()
    {
        var pool = new TrackingPool<(object?, int)>();
        using var values = new PooledArray<(object?, int)>(4, pool: pool);
        var rental = Assert.Single(pool.Active);
        (object?, int) key = (new object(), 1);
        values.Add(key);
        values.Add((new object(), 2));
        values.Add(key);
        values.Add((new object(), 3));
        values.RemoveAt(1);
        Assert.Null(rental[3].Item1);
        values.Pop();
        Assert.Null(rental[2].Item1);
        values.RemoveAll(new[] { key });
        Assert.Null(rental[1].Item1);
        values.Add(key);
        values.Clear();
        Assert.Null(rental[0].Item1);
    }

    /// <summary>Only active slots are cleared in place; each return carries the configured flag.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ClearAndDispose_RespectPolicy(bool clear)
    {
        var pool = new TrackingPool<int>();
        var values = new PooledArray<int>(2, clear, pool);
        var rental = Assert.Single(pool.Active);
        rental[1] = 99;
        values.Add(42);
        values.Clear();
        Assert.Equal(0, values.Count);
        if (clear)
            Assert.Equal(0, rental[0]);
        Assert.Equal(99, rental[1]);
        Assert.Empty(pool.Returns);
        values.EnsureCapacity(8);
        values.Dispose();
        values.Dispose();
        Assert.Empty(pool.Active);
        Assert.Equal(new[] { clear, clear }, pool.Returns);
    }

    /// <summary>Disposal takes precedence over all input checks and prevents further rentals.</summary>
    [Fact]
    public void Disposed_RejectsEveryOperation()
    {
        var pool = new TrackingPool<int>();
        var values = new PooledArray<int>(pool: pool);
        values.Dispose();
        Assert.Throws<ObjectDisposedException>(() => values.Count);
        Assert.Throws<ObjectDisposedException>(() => values.Capacity);
        Assert.Throws<ObjectDisposedException>(() => { _ = values.Span; });
        Assert.Throws<ObjectDisposedException>(() => { _ = values.ReadOnlySpan; });
        Assert.Throws<ObjectDisposedException>(() => { _ = values[0]; });
        Assert.Throws<ObjectDisposedException>(() => values.EnsureCapacity(-1));
        Assert.Throws<ObjectDisposedException>(() => values.TrimExcess());
        Assert.Throws<ObjectDisposedException>(() => values.Add(1));
        Assert.Throws<ObjectDisposedException>(() => values.AddRange(null!));
        Assert.Throws<ObjectDisposedException>(() => values.AddRange(ReadOnlySpan<int>.Empty));
        Assert.Throws<ObjectDisposedException>(() => values.Remove(1));
        Assert.Throws<ObjectDisposedException>(() => values.RemoveAt(0));
        Assert.Throws<ObjectDisposedException>(() => values.RemoveAll(Array.Empty<int>()));
        Assert.Throws<ObjectDisposedException>(() => values.Pop());
        Assert.Throws<ObjectDisposedException>(() => values.TryPop(out _));
        Assert.Throws<ObjectDisposedException>(() => values.Contains(1));
        Assert.Throws<ObjectDisposedException>(() => values.IndexOf(1));
        Assert.Throws<ObjectDisposedException>(() => values.Clear());
        Assert.Equal(0, pool.Rents);
        Assert.Empty(pool.Returns);
    }

    private sealed class TrackingPool<T> : ArrayPool<T>
    {
        public HashSet<T[]> Active { get; } = new();
        public List<bool> Returns { get; } = new();
        public int Rents { get; private set; }
        public int Extra { get; set; }
        public bool RejectRent { get; set; }

        public override T[] Rent(int minimumLength)
        {
            Rents++;
            if (RejectRent)
                throw new InvalidOperationException();
            var array = new T[minimumLength + Extra];
            Active.Add(array);
            return array;
        }

        public override void Return(T[] array, bool clearArray = false)
        {
            Assert.True(Active.Remove(array));
            Returns.Add(clearArray);
            if (clearArray)
                Array.Clear(array);
        }
    }
}
