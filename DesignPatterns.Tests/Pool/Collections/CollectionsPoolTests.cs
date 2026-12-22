using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using DesignPatterns.Pool.Collections;

namespace DesignPatterns.Tests.Pool.Collections;

/// <summary>Shared pool contracts and collection-specific retention tests.</summary>
public class CollectionsPoolTests
{
    /// <summary>Lists use capacity even when the count is zero.</summary>
    [Fact]
    public void List_UsesCapacityWithoutResizing()
    {
        Verify<List<object>>(CollectionsPool.RentList<object>, CollectionsPool.Return,
            ListPool<object>.Configure, () => ListPool<object>.Statistics, (list, value) => list.Add(value));

        ListPool<object>.Configure(new CollectionPoolOptions(maxRetainedCapacity: 13));
        var list = new List<object>(13);
        CollectionsPool.Return(list);
        Assert.Same(list, CollectionsPool.RentList<object>(9));
        Assert.Equal(13, list.Capacity);
        CollectionsPool.Return(new List<object>(14));
        Assert.Equal(1, ListPool<object>.Statistics.DiscardedCount);
    }

    /// <summary>Sets use the pre-clear count and release their elements.</summary>
    [Fact]
    public void HashSet_UsesCount()
    {
        Verify<HashSet<object>>(CollectionsPool.RentHashSet<object>, CollectionsPool.Return,
            HashSetPool<object>.Configure, () => HashSetPool<object>.Statistics, (set, value) => set.Add(value));
    }

    /// <summary>Dictionaries release both keys and values.</summary>
    [Fact]
    public void Dictionary_UsesCount()
    {
        Verify<Dictionary<object, object>>(CollectionsPool.RentDictionary<object, object>, CollectionsPool.Return,
            DictionaryPool<object, object>.Configure, () => DictionaryPool<object, object>.Statistics,
            (map, value) => map.Add(value, value));
    }

    /// <summary>Queues use the pre-clear count and release their elements.</summary>
    [Fact]
    public void Queue_UsesCount()
    {
        Verify<Queue<object>>(CollectionsPool.RentQueue<object>, CollectionsPool.Return,
            QueuePool<object>.Configure, () => QueuePool<object>.Statistics, (queue, value) => queue.Enqueue(value));
    }

    /// <summary>Stacks use the pre-clear count and release their elements.</summary>
    [Fact]
    public void Stack_UsesCount()
    {
        Verify<Stack<object>>(CollectionsPool.RentStack<object>, CollectionsPool.Return,
            StackPool<object>.Configure, () => StackPool<object>.Statistics, (stack, value) => stack.Push(value));
    }

    /// <summary>Returning a linked list detaches its nodes.</summary>
    [Fact]
    public void LinkedList_UsesCountAndDetachesNodes()
    {
        Verify<LinkedList<object>>(CollectionsPool.RentLinkedList<object>, CollectionsPool.Return,
            LinkedListPool<object>.Configure, () => LinkedListPool<object>.Statistics,
            (list, value) => list.AddLast(value));
        var list = new LinkedList<int>();
        var node = list.AddLast(1);
        CollectionsPool.Return(list);
        Assert.Null(node.List);
        Assert.NotSame(node, CollectionsPool.RentLinkedList<int>().AddLast(2));
    }

    /// <summary>Custom comparers never leak into default rentals.</summary>
    [Fact]
    public void Return_RejectsCustomComparers()
    {
        HashSetPool<string>.Configure(new CollectionPoolOptions());
        DictionaryPool<string, int>.Configure(new CollectionPoolOptions());
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "a" };
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["a"] = 1 };
        CollectionsPool.Return(set);
        CollectionsPool.Return(map);
        Assert.Empty(set);
        Assert.Empty(map);
        Assert.Equal(1, HashSetPool<string>.Statistics.DiscardedCount);
        Assert.Equal(1, DictionaryPool<string, int>.Statistics.DiscardedCount);
        Assert.Same(EqualityComparer<string>.Default, CollectionsPool.RentHashSet<string>().Comparer);
        Assert.Same(EqualityComparer<string>.Default, CollectionsPool.RentDictionary<string, int>().Comparer);
    }

    /// <summary>A drained collection with a large buffer must not be rooted by the pool.</summary>
    [Fact]
    public void Return_DoesNotRootOversizedBuffers()
    {
        var references = ReturnDrainedCollections();
        GC.Collect();
        Assert.All(references, reference => Assert.False(reference.IsAlive));
        Assert.Equal(0, StackPool<int>.Statistics.RetainedCount);
        Assert.Equal(0, QueuePool<int>.Statistics.RetainedCount);
        Assert.Equal(0, DictionaryPool<int, int>.Statistics.RetainedCount);
        Assert.Equal(0, HashSetPool<int>.Statistics.RetainedCount);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] ReturnDrainedCollections()
    {
        var queue = new Queue<int>();
        var stack = new Stack<int>();
        var set = new HashSet<int>();
        var map = new Dictionary<int, int>();
        for (var i = 0; i < 8192; i++)
        {
            queue.Enqueue(i);
            stack.Push(i);
            set.Add(i);
            map.Add(i, i);
        }

        while (queue.Count != 0)
        {
            queue.Dequeue();
            stack.Pop();
        }

        set.Clear();
        map.Clear();
        CollectionsPool.Return(queue);
        CollectionsPool.Return(stack);
        CollectionsPool.Return(set);
        CollectionsPool.Return(map);
        return [new(queue), new(stack), new(set), new(map)];
    }

    /// <summary>Invalid limits fail before publication; zero count limits disable retention.</summary>
    [Fact]
    public void Configure_ValidatesAndResets()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CollectionPoolOptions(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CollectionPoolOptions(1, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new CollectionPoolOptions(1, 1, -1));
        Assert.Throws<ArgumentNullException>(() => ListPool<int>.Configure(null!));
        ListPool<int>.Configure(new CollectionPoolOptions(1, int.MaxValue, 1));
        ListPool<int>.Return(ListPool<int>.Rent());
        Assert.Equal(1, ListPool<int>.Statistics.RetainedCount);
        ListPool<int>.Configure(new CollectionPoolOptions(0));
        Assert.Equal(0, ListPool<int>.Statistics.RentCount);
        ListPool<int>.Return(new List<int>());
        Assert.Equal(0, ListPool<int>.Statistics.RetainedCount);
        Assert.Equal(1, ListPool<int>.Statistics.DiscardedCount);
    }

    private static void Verify<T>(Func<int, T> rent, Action<T> release, Action<CollectionPoolOptions> configure,
        Func<CollectionPoolStatistics> statistics, Action<T, object> add) where T : class, System.Collections.IEnumerable
    {
        configure(new CollectionPoolOptions(1, 32, 2));
        Assert.Throws<ArgumentNullException>(() => release(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => rent(-1));
        var small = rent(3);
        var sameBucket = rent(4);
        var large = rent(8);
        var empty = rent(0);
        var oversized = rent(33);
        Fill(small, 3, add);
        Fill(sameBucket, 4, add);
        Fill(large, 8, add);
        Fill(oversized, 33, add);
        release(oversized);
        Assert.Empty(oversized);
        Assert.Equal(0, statistics().RetainedCount);
        Parallel.For(0, 16, _ => release(small));
        Assert.Equal(1, statistics().RetainedCount);
        release(sameBucket);
        Assert.Empty(sameBucket);
        Assert.Equal(1, statistics().RetainedCount);
        release(large);
        release(empty);
        var snapshot = statistics();
        Assert.Equal(2, snapshot.RetainedCount);
        Assert.Equal(20, snapshot.ReturnCount);
        Assert.Equal(18, snapshot.DiscardedCount);
        Assert.NotSame(large, rent(9));
        Assert.Same(small, rent(4));
        Assert.Same(large, rent(1));
        Assert.Empty(small);
        Assert.Empty(large);
        Assert.Equal(2, statistics().HitCount);
        Assert.Equal(6, statistics().MissCount);
        release(empty);
        Assert.Same(empty, rent(0));

        var reference = AddAndReturn(empty, add, release);
        GC.Collect();
        Assert.False(reference.IsAlive);
        GC.KeepAlive(empty);

        configure(new CollectionPoolOptions(2, 32, 2));
        var active = new ConcurrentDictionary<T, byte>(ReferenceEqualityComparer.Instance);
        Parallel.For(0, 2000, _ =>
        {
            var item = rent(0);
            Assert.True(active.TryAdd(item, 0));
            Assert.Empty(item);
            add(item, new object());
            Assert.True(active.TryRemove(item, out var unused));
            release(item);
        });
        snapshot = statistics();
        Assert.Equal(2000, snapshot.RentCount);
        Assert.Equal(2000, snapshot.ReturnCount);
        Assert.InRange(snapshot.RetainedCount, 0, 2);
        Assert.Equal(snapshot.ReturnCount, snapshot.HitCount + snapshot.DiscardedCount + snapshot.RetainedCount);
    }

    private static void Fill<T>(T item, int count, Action<T, object> add)
    {
        for (var i = 0; i < count; i++)
        {
            add(item, new object());
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference AddAndReturn<T>(T item, Action<T, object> add, Action<T> release)
    {
        var element = new object();
        add(item, element);
        release(item);
        return new WeakReference(element);
    }
}
