using System.Collections.Concurrent;
using DesignPatterns.Structural;

namespace DesignPatterns.Tests.Structural;

/// <summary>
/// Tests for <see cref="FlyweightFactory{TKey,TFlyweight}"/>.
/// </summary>
/// <remarks>
/// Every test builds its own factory, so the tests are independent of each other and of the execution order.
/// </remarks>
public class FlyweightFactoryTests
{
    private const int ConcurrentThreadCount = 16;

    /// <summary>
    /// Verifies that requesting an equal key returns the same flyweight instance.
    /// </summary>
    [Fact]
    public void GetFlyweight_ReturnsSameInstance_ForEqualKeys()
    {
        var factory = new FlyweightFactory<string, IShape>(key => new Circle(key));

        var first = factory.GetFlyweight("circle");
        var second = factory.GetFlyweight(new string("circle".ToCharArray()));

        Assert.Same(first, second);
    }

    /// <summary>
    /// Verifies that flyweights are created lazily and only once for a key.
    /// </summary>
    [Fact]
    public void GetFlyweight_CreatesLazilyAndOnlyOnce()
    {
        var creatorCalls = 0;
        var factory = new FlyweightFactory<string, IShape>(key =>
        {
            creatorCalls++;
            return new Circle(key);
        });

        Assert.False(factory.Contains("circle"));
        Assert.False(factory.TryGetFlyweight("circle", out _));
        Assert.Equal(0, factory.Count);
        Assert.Empty(factory.Keys);
        Assert.Equal(0, creatorCalls);

        var first = factory.GetFlyweight("circle");
        var second = factory.GetFlyweight("circle");

        Assert.Same(first, second);
        Assert.Equal(1, creatorCalls);
        Assert.True(factory.Contains("circle"));
        Assert.True(factory.TryGetFlyweight("circle", out var found));
        Assert.Same(first, found);
        Assert.Equal(1, factory.Count);
    }

    /// <summary>
    /// Verifies that a creator that returns <see langword="null"/> is reported and retried on the next request.
    /// </summary>
    [Fact]
    public void GetFlyweight_ThrowsAndRetries_WhenCreatorReturnsNull()
    {
        var creatorCalls = 0;
        var factory = new FlyweightFactory<string, IShape>(_ =>
        {
            creatorCalls++;
            return null!;
        });

        var exception = Assert.Throws<InvalidOperationException>(() => factory.GetFlyweight("missing"));

        Assert.Contains("missing", exception.Message);
        Assert.False(factory.Contains("missing"));
        Assert.Throws<InvalidOperationException>(() => factory.GetFlyweight("missing"));
        Assert.Equal(2, creatorCalls);
    }

    /// <summary>
    /// Verifies that a creator exception is not cached and a later request retries the creation.
    /// </summary>
    [Fact]
    public void GetFlyweight_Retries_WhenCreatorThrows()
    {
        var creatorCalls = 0;
        var factory = new FlyweightFactory<string, IShape>(key =>
        {
            if (Interlocked.Increment(ref creatorCalls) == 1)
            {
                throw new NotSupportedException("Creation failed.");
            }

            return new Circle(key);
        });

        var exception = Assert.Throws<NotSupportedException>(() => factory.GetFlyweight("circle"));
        var flyweight = factory.GetFlyweight("circle");

        Assert.Equal("Creation failed.", exception.Message);
        Assert.IsType<Circle>(flyweight);
        Assert.Equal(2, creatorCalls);
    }

    /// <summary>
    /// Verifies that a creator that requests its own key is rejected rather than recursing forever.
    /// </summary>
    [Fact]
    public void GetFlyweight_Throws_WhenCreatorRequestsItsOwnKey()
    {
        FlyweightFactory<string, IShape> factory = null!;
        factory = new FlyweightFactory<string, IShape>(key => factory!.GetFlyweight(key));

        Assert.Throws<InvalidOperationException>(() => factory.GetFlyweight("recursive"));
        Assert.False(factory.Contains("recursive"));
    }

    /// <summary>
    /// Verifies that a creator can request a different key from the same factory.
    /// </summary>
    [Fact]
    public void GetFlyweight_CreatesNestedFlyweight_ForDifferentKey()
    {
        FlyweightFactory<string, IShape> factory = null!;
        factory = new FlyweightFactory<string, IShape>(key =>
            key == "outer" ? new CompositeShape(factory!.GetFlyweight("inner")) : new Circle(key));

        var outer = Assert.IsType<CompositeShape>(factory.GetFlyweight("outer"));

        Assert.Equal("inner", outer.Inner.Name);
        Assert.Equal(2, factory.Count);
    }

    /// <summary>
    /// Verifies that simultaneous first requests create and return exactly one shared flyweight.
    /// </summary>
    [Fact]
    public void GetFlyweight_CreatesOnce_WhenRequestedConcurrently()
    {
        var creatorCalls = 0;
        var factory = new FlyweightFactory<string, IShape>(key =>
        {
            Interlocked.Increment(ref creatorCalls);

            // Widen the race window so that concurrent first requests overlap with creation.
            Thread.Sleep(50);
            return new Circle(key);
        });
        var flyweights = new IShape[ConcurrentThreadCount];

        RunConcurrently(index => flyweights[index] = factory.GetFlyweight("shared"));

        Assert.Equal(1, Volatile.Read(ref creatorCalls));
        Assert.All(flyweights, flyweight => Assert.Same(flyweights[0], flyweight));
    }

    /// <summary>
    /// Verifies that creators for different keys can run concurrently without losing either flyweight.
    /// </summary>
    [Fact]
    public void GetFlyweight_CreatesDifferentKeysConcurrently()
    {
        var factory = new FlyweightFactory<int, IShape>(key => new Circle(key.ToString()));

        RunConcurrently(index => factory.GetFlyweight(index));

        Assert.Equal(ConcurrentThreadCount, factory.Count);
        Assert.All(Enumerable.Range(0, ConcurrentThreadCount), key => Assert.True(factory.Contains(key)));
    }

    /// <summary>
    /// Verifies that <see cref="FlyweightFactory{TKey, TFlyweight}.TryGetFlyweight"/> returns false without creating a
    /// missing flyweight.
    /// </summary>
    [Fact]
    public void TryGetFlyweight_ReturnsFalse_WhenKeyIsMissing()
    {
        var factory = new FlyweightFactory<string, IShape>(key => new Circle(key));

        Assert.False(factory.TryGetFlyweight("missing", out var flyweight));
        Assert.Null(flyweight);
        Assert.Equal(0, factory.Count);
    }

    /// <summary>
    /// Verifies that removing a flyweight stops sharing it but does not affect a client that already holds it.
    /// </summary>
    [Fact]
    public void Remove_StopsSharingFlyweight_WithoutChangingExistingReference()
    {
        var factory = new FlyweightFactory<string, IShape>(key => new Circle(key));
        var original = factory.GetFlyweight("circle");

        Assert.True(factory.Remove("circle"));
        Assert.False(factory.Remove("circle"));
        Assert.False(factory.Contains("circle"));
        Assert.Equal("circle", original.Name);
        Assert.NotSame(original, factory.GetFlyweight("circle"));
    }

    /// <summary>
    /// Verifies that clearing the factory stops sharing all flyweights without affecting existing references.
    /// </summary>
    [Fact]
    public void Clear_StopsSharingAllFlyweights()
    {
        var factory = new FlyweightFactory<string, IShape>(key => new Circle(key));
        var original = factory.GetFlyweight("circle");
        factory.GetFlyweight("square");

        factory.Clear();

        Assert.Equal(0, factory.Count);
        Assert.Empty(factory.Keys);
        Assert.Equal("circle", original.Name);
        Assert.NotSame(original, factory.GetFlyweight("circle"));
    }

    /// <summary>
    /// Verifies that a key comparer can make different keys identify the same flyweight.
    /// </summary>
    [Fact]
    public void Constructor_UsesProvidedComparer()
    {
        var factory = new FlyweightFactory<string, IShape>(key => new Circle(key), StringComparer.OrdinalIgnoreCase);

        Assert.Same(factory.GetFlyweight("circle"), factory.GetFlyweight("CIRCLE"));
        Assert.Equal(["circle"], factory.Keys);
    }

    /// <summary>
    /// Verifies that a null comparer falls back to the default key comparer.
    /// </summary>
    [Fact]
    public void Constructor_UsesDefaultComparer_WhenComparerIsNull()
    {
        var factory = new FlyweightFactory<string, IShape>(key => new Circle(key), null);

        Assert.NotSame(factory.GetFlyweight("circle"), factory.GetFlyweight("CIRCLE"));
    }

    /// <summary>
    /// Verifies that value-type and tuple keys are supported.
    /// </summary>
    [Fact]
    public void GetFlyweight_SupportsValueTypeAndTupleKeys()
    {
        var numbers = new FlyweightFactory<int, IShape>(key => new Circle(key.ToString()));
        var composites =
            new FlyweightFactory<(string Name, int Size), IShape>(key => new Circle($"{key.Name}-{key.Size}"));

        Assert.Equal("7", numbers.GetFlyweight(7).Name);
        Assert.Same(composites.GetFlyweight(("circle", 2)), composites.GetFlyweight(("circle", 2)));
    }

    /// <summary>
    /// Verifies that <see cref="FlyweightFactory{TKey, TFlyweight}.Keys"/> is a snapshot and excludes a flyweight that
    /// has not finished being created.
    /// </summary>
    [Fact]
    public async Task Keys_ReturnsSnapshot_AndExcludesUnfinishedFlyweight()
    {
        using var creationStarted = new ManualResetEventSlim();
        using var finishCreation = new ManualResetEventSlim();
        var factory = new FlyweightFactory<string, IShape>(key =>
        {
            creationStarted.Set();
            finishCreation.Wait();
            return new Circle(key);
        });
        var creation = Task.Run(() => factory.GetFlyweight("pending"));
        Assert.True(creationStarted.Wait(TimeSpan.FromSeconds(5)));

        var keys = factory.Keys;
        Assert.Empty(keys);
        finishCreation.Set();
        Assert.IsType<Circle>(await creation);

        Assert.Empty(keys);
        Assert.Equal(["pending"], factory.Keys);
    }

    /// <summary>
    /// Verifies that a null creator is rejected by the constructor.
    /// </summary>
    [Fact]
    public void Constructor_Throws_WhenCreatorIsNull()
    {
        Assert.Throws<ArgumentNullException>(() => new FlyweightFactory<string, IShape>(null!));
    }

    /// <summary>
    /// Verifies that public operations reject a null key.
    /// </summary>
    [Fact]
    public void Operations_Throw_WhenKeyIsNull()
    {
        var factory = new FlyweightFactory<string, IShape>(key => new Circle(key));

        AssertRejectsNullKey(() => factory.GetFlyweight(null!));
        AssertRejectsNullKey(() => factory.TryGetFlyweight(null!, out _));
        AssertRejectsNullKey(() => factory.Contains(null!));
        AssertRejectsNullKey(() => factory.Remove(null!));
    }

    /// <summary>
    /// Verifies that the interface variance permits a factory of concrete flyweights to serve as a factory of their
    /// base interface with a narrower key type.
    /// </summary>
    [Fact]
    public void Interface_SupportsVariance()
    {
        IFlyweightFactory<string, IShape> factory =
            new FlyweightFactory<object, Circle>(key => new Circle(key.ToString()!));

        Assert.Equal("circle", factory.GetFlyweight("circle").Name);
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

    private sealed class Circle : IShape
    {
        public Circle(string name)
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
