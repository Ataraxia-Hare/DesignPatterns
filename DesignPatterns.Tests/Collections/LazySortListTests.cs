using System.Collections;
using DesignPatterns.Collections;

namespace DesignPatterns.Tests.Collections;

/// <summary>Tests deferred ordering and mutation of <see cref="LazySortList{T}"/>.</summary>
public class LazySortListTests
{
    /// <summary>Empty and singleton lists never need comparisons.</summary>
    [Fact]
    public void EnsureSorted_TrivialLists_SkipComparisons()
    {
        var comparer = new CountingComparer();
        var list = new LazySortList<int>(comparer);
        Assert.True(list.IsSorted);
        Assert.Empty(list);
        Assert.Equal(-1, list.IndexOf(1));
        list.Add(1);
        list[0] = 2;
        list.EnsureSorted();
        Assert.True(list.IsSorted);
        Assert.Equal(2, list[0]);
        Assert.Equal(0, comparer.Calls);
    }

    /// <summary>Batching performs the same comparisons as one list sort and caches the result.</summary>
    [Fact]
    public void EnsureSorted_BatchedAdds_SortOncePerBatch()
    {
        var comparer = new CountingComparer();
        var list = new LazySortList<int>(comparer) { 3, 1 };
        list.AddRange(new[] { 2, 1 });
        list.Capacity = 16;
        Assert.Equal(16, list.Capacity);
        Assert.Equal(4, list.Count);
        var found = list.Contains(2);
        Assert.True(found);
        Assert.False(list.IsSorted);
        Assert.Equal(0, comparer.Calls);

        list.EnsureSorted();
        var baseline = new CountingComparer();
        new List<int> { 3, 1, 2, 1 }.Sort(baseline);
        Assert.True(list.IsSorted);
        Assert.Equal(baseline.Calls, comparer.Calls);
        list.AddRange(Array.Empty<int>());
        list.EnsureSorted();
        list.Sort();
        list.Sort(comparer);
        Assert.Equal(0, list.IndexOf(1));
        Assert.Equal(new[] { 1, 1, 2, 3 }, list);
        Assert.Equal(baseline.Calls, comparer.Calls);

        list.Add(0);
        Assert.False(list.IsSorted);
        Assert.Equal(baseline.Calls, comparer.Calls);
        Assert.Equal(0, list[0]);
        Assert.True(comparer.Calls > baseline.Calls);
    }

    /// <summary>Removal by value preserves known order without comparing sort keys.</summary>
    [Fact]
    public void Remove_BeforeAndAfterSort_PreservesState()
    {
        var comparer = new CountingComparer();
        var list = new LazySortList<int>(comparer) { 4, 2, 3, 1 };
        Assert.False(list.Remove(0));
        Assert.True(list.Remove(2));
        Assert.False(list.IsSorted);
        Assert.Equal(0, comparer.Calls);
        list.Sort();
        var calls = comparer.Calls;
        Assert.True(list.Remove(3));
        Assert.True(list.IsSorted);
        Assert.Equal(new[] { 1, 4 }, list);
        Assert.Equal(calls, comparer.Calls);
        list.Add(0);
        list.Remove(1);
        list.Remove(4);
        Assert.True(list.IsSorted);
        Assert.Equal(calls, comparer.Calls);
    }

    /// <summary>All positions refer to sorted order, including writes.</summary>
    [Fact]
    public void PositionalOperations_SortBeforeAccess()
    {
        var list = new LazySortList<int> { 5, 1, 3 };
        list[0] = 7;
        Assert.False(list.IsSorted);
        Assert.Equal(2, list.IndexOf(7));
        Assert.True(list.IsSorted);
        list.Add(0);
        list.RemoveAt(1);
        Assert.True(list.IsSorted);
        Assert.Equal(new[] { 0, 5, 7 }, list);
    }

    /// <summary>Invalid positions and capacity fail without sorting.</summary>
    [Fact]
    public void InvalidArguments_DoNotSort()
    {
        var list = new LazySortList<int> { 2, 1 };
        Assert.Throws<ArgumentOutOfRangeException>(() => list[-1]);
        Assert.Throws<ArgumentOutOfRangeException>(() => list[2] = 0);
        Assert.Throws<ArgumentOutOfRangeException>(() => list.RemoveAt(2));
        Assert.Throws<ArgumentOutOfRangeException>(() => list.Capacity = 1);
        Assert.Throws<ArgumentNullException>("collection", () => list.AddRange(null!));
        Assert.False(list.IsSorted);
    }

    /// <summary>A new ordering persists through additions and clear until reset to the default.</summary>
    [Fact]
    public void Sort_ReplacesAndRetainsComparer()
    {
        var list = new LazySortList<int>(null) { 2, 1 };
        list.Sort();
        list.Sort(Comparer<int>.Create((x, y) => y.CompareTo(x)));
        Assert.Equal(2, list[0]);
        list.Add(3);
        Assert.Equal(3, list[0]);
        list.Add(4);
        list.Clear();
        Assert.True(list.IsSorted);
        Assert.Empty(list);
        list.AddRange(new[] { 1, 2 });
        Assert.Equal(2, list[0]);
        list.Sort(null);
        Assert.Equal(1, list[0]);
    }

    /// <summary>Custom comparison does not redefine value equality or discard nulls.</summary>
    [Fact]
    public void CustomComparer_AllowsNullsAndDistinctEquivalentKeys()
    {
        var list = new LazySortList<string?>(StringComparer.OrdinalIgnoreCase) { "B", null, "a", null };
        var found = list.Contains("b");
        Assert.False(found);
        Assert.False(list.Remove("b"));
        Assert.Equal(-1, list.IndexOf("b"));
        Assert.Equal(new string?[] { null, null, "a", "B" }, list);
        Assert.True(list.Remove(null));
        Assert.Equal(0, list.IndexOf(null));
    }

    /// <summary>All enumeration paths sort when requesting the enumerator.</summary>
    [Fact]
    public void GetEnumerator_SortsImmediatelyForAllInterfaces()
    {
        var list = new LazySortList<int> { 3, 2 };
        using var direct = list.GetEnumerator();
        Assert.True(list.IsSorted);
        list.Sort();
        Assert.True(direct.MoveNext());
        Assert.Equal(2, direct.Current);
        list.Add(1);
        Assert.Throws<InvalidOperationException>(() => direct.MoveNext());
        using var generic = ((IEnumerable<int>)list).GetEnumerator();
        Assert.True(list.IsSorted);
        Assert.True(generic.MoveNext());
        Assert.Equal(1, generic.Current);
        list.Add(0);
        var untyped = ((IEnumerable)list).GetEnumerator();
        Assert.True(list.IsSorted);
        Assert.True(untyped.MoveNext());
        Assert.Equal(0, untyped.Current);
        list.Sort(Comparer<int>.Create((x, y) => y.CompareTo(x)));
        Assert.Throws<InvalidOperationException>(() => untyped.MoveNext());
    }

    /// <summary>A failed comparer change leaves the new comparer active and the order unknown.</summary>
    [Fact]
    public void Sort_ComparisonFails_RetriesUntilRecovered()
    {
        var list = new LazySortList<int> { 2, 1 };
        list.Sort();
        var failing = Comparer<int>.Create((x, y) => throw new FormatException());
        var error = Assert.Throws<InvalidOperationException>(() => list.Sort(failing));
        Assert.IsType<FormatException>(error.InnerException);
        Assert.False(list.IsSorted);
        Assert.Throws<InvalidOperationException>(() => list.EnsureSorted());
        Assert.False(list.IsSorted);
        Assert.Equal(2, list.Count);
        list.Sort(null);
        Assert.True(list.IsSorted);
        Assert.Equal(new[] { 1, 2 }, list);
    }

    /// <summary>Self-append duplicates the backing data without starting a sorted enumeration.</summary>
    [Fact]
    public void AddRange_Self_DoesNotSort()
    {
        var comparer = new CountingComparer();
        var list = new LazySortList<int>(comparer) { 2, 1 };
        list.AddRange(list);
        Assert.Equal(0, comparer.Calls);
        Assert.Equal(new[] { 1, 1, 2, 2 }, list);
    }

    /// <summary>Partial appends invalidate the order even when the input throws.</summary>
    [Fact]
    public void AddRange_InterruptedEnumeration_RetainsAppendedItems()
    {
        var list = new LazySortList<int> { 2 };
        Assert.Throws<FormatException>(() => list.AddRange(Interrupted()));
        Assert.False(list.IsSorted);
        Assert.Equal(new[] { 1, 2 }, list);

        static IEnumerable<int> Interrupted()
        {
            yield return 1;
            throw new FormatException();
        }
    }

    /// <summary>Interface mutations defer sorting, and copies respect the offset and cached order.</summary>
    [Fact]
    public void Collection_CopyTo_SortsOnceAndPreservesSurroundingValues()
    {
        var comparer = new CountingComparer();
        ICollection<int> collection = new LazySortList<int>(comparer);
        Assert.False(collection.IsReadOnly);
        collection.Add(3);
        collection.Add(1);
        collection.Add(2);
        Assert.True(collection.Remove(2));
        Assert.Equal(0, comparer.Calls);

        var array = new[] { 7, 0, 0, 8 };
        collection.CopyTo(array, 1);
        Assert.Equal(new[] { 7, 1, 3, 8 }, array);
        var calls = comparer.Calls;
        Assert.True(calls > 0);
        collection.CopyTo(array, 2);
        Assert.Equal(new[] { 7, 1, 1, 3 }, array);
        Assert.Equal(calls, comparer.Calls);
        collection.Clear();
        collection.CopyTo(array, array.Length);
    }

    /// <summary>Invalid destinations are rejected before comparisons occur.</summary>
    [Fact]
    public void CopyTo_InvalidDestination_DoesNotSort()
    {
        var list = new LazySortList<int> { 2, 1 };
        var array = new int[2];
        Assert.Throws<ArgumentNullException>("array", () => list.CopyTo(null!, 0));
        Assert.Throws<ArgumentOutOfRangeException>("arrayIndex", () => list.CopyTo(array, -1));
        Assert.Throws<ArgumentException>(() => list.CopyTo(array, 1));
        Assert.False(list.IsSorted);
    }

    /// <summary>Bulk copying from another lazy list applies only the source ordering.</summary>
    [Fact]
    public void AddRange_LazySource_SortsOnlySource()
    {
        var source = new LazySortList<int>(Comparer<int>.Create((x, y) => y.CompareTo(x))) { 1, 3 };
        var target = new LazySortList<int> { 2 };
        target.AddRange(source);
        Assert.True(source.IsSorted);
        Assert.False(target.IsSorted);
        Assert.Equal(new[] { 3, 1 }, new List<int>(source));
        Assert.Equal(new[] { 1, 2, 3 }, target);
    }

    private sealed class CountingComparer : IComparer<int>
    {
        public int Calls { get; private set; }

        public int Compare(int x, int y)
        {
            Calls++;
            return x.CompareTo(y);
        }
    }
}
