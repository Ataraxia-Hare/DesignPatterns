using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using DesignPatterns.Structural;

namespace DesignPatterns.Tests.Structural;

/// <summary>
/// Tests for <see cref="WeakFlyweightFactory{TKey,TFlyweight}"/>.
/// </summary>
/// <remarks>
/// Every test builds its own factory, so the tests are independent of each other and of the execution order.
/// </remarks>
public class WeakFlyweightFactoryTests
{
    private const int ConcurrentThreadCount = 16;

    /// <summary>
    /// Verifies that requesting an equal key returns the same live flyweight instance.
    /// </summary>
    [Fact]
    public void GetFlyweight_ReturnsSameInstance_WhileFlyweightIsAlive()
    {
        var factory = new WeakFlyweightFactory<string, IShape>(key => new Shape(key));
        var first = factory.GetFlyweight("shape");

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.Same(first, factory.GetFlyweight("shape"));
        Assert.True(factory.Contains("shape"));
        Assert.True(factory.TryGetFlyweight("shape", out var found));
        Assert.Same(first, found);
        GC.KeepAlive(first);
    }

    /// <summary>
    /// Verifies that a collected flyweight is no longer present and a later request creates a new instance.
    /// </summary>
    [Fact]
    public void GetFlyweight_RecreatesFlyweight_AfterCollection()
    {
        var factory = new WeakFlyweightFactory<string, IShape>(key => new Shape(key));
        var weak = CreateAndRelease(factory, "shape");

        CollectUntilDead(weak);

        Assert.False(factory.Contains("shape"));
        Assert.False(factory.TryGetFlyweight("shape", out var missing));
        Assert.Null(missing);
        Assert.Equal(0, factory.Count);
        Assert.Empty(factory.Keys);

        var recreated = factory.GetFlyweight("shape");

        Assert.Equal("shape", recreated.Name);
        Assert.True(factory.Contains("shape"));
        GC.KeepAlive(recreated);
    }

    /// <summary>
    /// Verifies that <see cref="WeakFlyweightFactory{TKey, TFlyweight}.Purge"/> removes entries whose flyweights were
    /// collected and reports the number removed.
    /// </summary>
    [Fact]
    public void Purge_RemovesCollectedEntries_AndReturnsTheirCount()
    {
        var factory = new WeakFlyweightFactory<int, IShape>(key => new Shape(key.ToString()));
        var weakReferences = Enumerable.Range(0, 5)
            .Select(key => CreateAndRelease(factory, key))
            .ToArray();

        foreach (var weak in weakReferences)
        {
            CollectUntilDead(weak);
        }

        Assert.Equal(5, factory.Purge());
        Assert.Equal(0, factory.Purge());
        Assert.Empty(factory.Keys);
    }

    /// <summary>
    /// Verifies that new entries automatically trigger purging of previously collected flyweights.
    /// </summary>
    [Fact]
    public void GetFlyweight_AutomaticallyPurgesCollectedEntries()
    {
        var factory = new WeakFlyweightFactory<int, IShape>(key => new Shape(key.ToString()));
        var weakReferences = Enumerable.Range(0, 50)
            .Select(key => CreateAndRelease(factory, key))
            .ToArray();

        foreach (var weak in weakReferences)
        {
            CollectUntilDead(weak);
        }

        var liveFlyweights = Enumerable.Range(100, 200)
            .Select(key => factory.GetFlyweight(key))
            .ToArray();

        Assert.Equal(200, factory.Count);
        Assert.Equal(200, factory.Keys.Count);
        Assert.Equal(0, factory.Purge());
        GC.KeepAlive(liveFlyweights);
    }

    /// <summary>
    /// Verifies that simultaneous first requests share exactly one live flyweight.
    /// </summary>
    [Fact]
    public void GetFlyweight_CreatesOnce_WhenRequestedConcurrently()
    {
        var creatorCalls = 0;
        var factory = new WeakFlyweightFactory<string, IShape>(key =>
        {
            Interlocked.Increment(ref creatorCalls);

            // Widen the race window so that concurrent first requests overlap with creation.
            Thread.Sleep(50);
            return new Shape(key);
        });
        var flyweights = new IShape[ConcurrentThreadCount];

        RunConcurrently(index => flyweights[index] = factory.GetFlyweight("shared"));

        Assert.Equal(1, Volatile.Read(ref creatorCalls));
        Assert.All(flyweights, flyweight => Assert.Same(flyweights[0], flyweight));
        GC.KeepAlive(flyweights);
    }

    /// <summary>
    /// Verifies that creators for different keys can run concurrently without losing flyweights.
    /// </summary>
    [Fact]
    public void GetFlyweight_CreatesDifferentKeysConcurrently()
    {
        var factory = new WeakFlyweightFactory<int, IShape>(key => new Shape(key.ToString()));
        var flyweights = new IShape[ConcurrentThreadCount];

        RunConcurrently(index => flyweights[index] = factory.GetFlyweight(index));

        Assert.Equal(ConcurrentThreadCount, factory.Count);
        Assert.All(Enumerable.Range(0, ConcurrentThreadCount), key => Assert.True(factory.Contains(key)));
        GC.KeepAlive(flyweights);
    }

    /// <summary>
    /// Verifies that a creator exception is not cached and a later request retries the creation.
    /// </summary>
    [Fact]
    public void GetFlyweight_Retries_WhenCreatorThrows()
    {
        var creatorCalls = 0;
        var factory = new WeakFlyweightFactory<string, IShape>(key =>
        {
            if (Interlocked.Increment(ref creatorCalls) == 1)
            {
                throw new NotSupportedException("Creation failed.");
            }

            return new Shape(key);
        });

        var exception = Assert.Throws<NotSupportedException>(() => factory.GetFlyweight("shape"));
        var flyweight = factory.GetFlyweight("shape");

        Assert.Equal("Creation failed.", exception.Message);
        Assert.Equal("shape", flyweight.Name);
        Assert.Equal(2, creatorCalls);
        GC.KeepAlive(flyweight);
    }

    /// <summary>
    /// Verifies that a creator that returns <see langword="null"/> is reported and retried on the next request.
    /// </summary>
    [Fact]
    public void GetFlyweight_ThrowsAndRetries_WhenCreatorReturnsNull()
    {
        var creatorCalls = 0;
        var factory = new WeakFlyweightFactory<string, IShape>(_ =>
        {
            creatorCalls++;
            return null!;
        });

        var exception = Assert.Throws<InvalidOperationException>(() => factory.GetFlyweight("missing"));

        Assert.Contains("missing", exception.Message);
        Assert.Throws<InvalidOperationException>(() => factory.GetFlyweight("missing"));
        Assert.Equal(2, creatorCalls);
    }

    /// <summary>
    /// Verifies that a creator that requests its own key is rejected rather than recursing forever.
    /// </summary>
    [Fact]
    public void GetFlyweight_Throws_WhenCreatorRequestsItsOwnKey()
    {
        WeakFlyweightFactory<string, IShape> factory = null!;
        factory = new WeakFlyweightFactory<string, IShape>(key => factory.GetFlyweight(key));

        Assert.Throws<InvalidOperationException>(() => factory.GetFlyweight("recursive"));
        Assert.False(factory.Contains("recursive"));
    }

    /// <summary>
    /// Verifies that a creator can request a different key from the same factory.
    /// </summary>
    [Fact]
    public void GetFlyweight_CreatesNestedFlyweight_ForDifferentKey()
    {
        WeakFlyweightFactory<string, IShape> factory = null!;
        factory = new WeakFlyweightFactory<string, IShape>(key =>
            key == "outer" ? new CompositeShape(factory.GetFlyweight("inner")) : new Shape(key));

        var outer = Assert.IsType<CompositeShape>(factory.GetFlyweight("outer"));

        Assert.Equal("inner", outer.Inner.Name);
        Assert.Equal(2, factory.Count);
        GC.KeepAlive(outer);
    }

    /// <summary>
    /// Verifies that removing an entry does not affect a flyweight already held by a client.
    /// </summary>
    [Fact]
    public void Remove_StopsSharingFlyweight_WithoutChangingExistingReference()
    {
        var factory = new WeakFlyweightFactory<string, IShape>(key => new Shape(key));
        var original = factory.GetFlyweight("shape");

        Assert.True(factory.Remove("shape"));
        Assert.False(factory.Remove("shape"));
        Assert.False(factory.Contains("shape"));
        Assert.Equal("shape", original.Name);
        Assert.NotSame(original, factory.GetFlyweight("shape"));
        GC.KeepAlive(original);
    }

    /// <summary>
    /// Verifies that clearing the factory removes its entries without affecting existing flyweights.
    /// </summary>
    [Fact]
    public void Clear_RemovesAllEntries()
    {
        var factory = new WeakFlyweightFactory<string, IShape>(key => new Shape(key));
        var original = factory.GetFlyweight("shape");
        factory.GetFlyweight("other");

        factory.Clear();

        Assert.Equal(0, factory.Count);
        Assert.Empty(factory.Keys);
        Assert.Equal("shape", original.Name);
        Assert.NotSame(original, factory.GetFlyweight("shape"));
        GC.KeepAlive(original);
    }

    /// <summary>
    /// Verifies that a key comparer can make different keys identify the same live flyweight.
    /// </summary>
    [Fact]
    public void Constructor_UsesProvidedComparer()
    {
        var factory = new WeakFlyweightFactory<string, IShape>(key => new Shape(key), StringComparer.OrdinalIgnoreCase);
        var original = factory.GetFlyweight("shape");

        Assert.Same(original, factory.GetFlyweight("SHAPE"));
        GC.KeepAlive(original);
    }

    /// <summary>
    /// Verifies that a null comparer falls back to the default key comparer.
    /// </summary>
    [Fact]
    public void Constructor_UsesDefaultComparer_WhenComparerIsNull()
    {
        var factory = new WeakFlyweightFactory<string, IShape>(key => new Shape(key), null);
        var first = factory.GetFlyweight("shape");
        var second = factory.GetFlyweight("SHAPE");

        Assert.NotSame(first, second);
        GC.KeepAlive(first);
        GC.KeepAlive(second);
    }

    /// <summary>
    /// Verifies that a null creator is rejected by the constructor.
    /// </summary>
    [Fact]
    public void Constructor_Throws_WhenCreatorIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new WeakFlyweightFactory<string, IShape>(null!));
    }

    /// <summary>
    /// Verifies that public operations reject a null key.
    /// </summary>
    [Fact]
    public void Operations_Throw_WhenKeyIsNull()
    {
        var factory = new WeakFlyweightFactory<string, IShape>(key => new Shape(key));

        AssertRejectsNullKey(() => factory.GetFlyweight(null!));
        AssertRejectsNullKey(() => factory.TryGetFlyweight(null!, out _));
        AssertRejectsNullKey(() => factory.Contains(null!));
        AssertRejectsNullKey(() => factory.Remove(null!));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference<IShape> CreateAndRelease<TKey>(WeakFlyweightFactory<TKey, IShape> factory, TKey key)
        where TKey : notnull
    {
        var flyweight = factory.GetFlyweight(key);
        return new WeakReference<IShape>(flyweight);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void CollectUntilDead(WeakReference<IShape> weakReference)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            if (!weakReference.TryGetTarget(out _))
            {
                return;
            }

            Thread.Sleep(10);
        }

        Assert.False(weakReference.TryGetTarget(out _),
            "The flyweight was not collected after repeated full collections.");
    }

    private static void AssertRejectsNullKey(Action action)
    {
        var exception = Assert.Throws<ArgumentNullException>(action);

        Assert.Equal("key", exception.ParamName);
    }

    private static void RunConcurrently(Action<int> action)
    {
        var failures = new ConcurrentQueue<Exception>();
        using var startSignal = new Barrier(ConcurrentThreadCount);

        var threads = Enumerable.Range(0, ConcurrentThreadCount)
            .Select(index => new Thread(() =>
            {
                startSignal.SignalAndWait();

                try
                {
                    action(index);
                }
                catch (Exception exception)
                {
                    failures.Enqueue(exception);
                }
            }))
            .ToArray();

        foreach (var thread in threads)
        {
            thread.Start();
        }

        foreach (var thread in threads)
        {
            thread.Join();
        }

        Assert.Empty(failures);
    }

    private interface IShape
    {
        string Name { get; }
    }

    private sealed class Shape : IShape
    {
        public Shape(string name)
        {
            Name = name;
        }

        public string Name { get; }
    }

    private sealed class CompositeShape : IShape
    {
        public CompositeShape(IShape inner)
        {
            Inner = inner;
        }

        public IShape Inner { get; }

        public string Name
        {
            get { return "composite"; }
        }
    }
}
