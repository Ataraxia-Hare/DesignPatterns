using System.Collections;
using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for aggregate factories and standard enumeration integration.
/// </summary>
public class AggregateTests
{
    /// <summary>
    /// Verifies that each enumeration requests a fresh cursor without advancing it.
    /// </summary>
    [Fact]
    public void GetEnumerator_CreatesIndependentIterators_BeforeTheFirstElement()
    {
        var calls = 0;
        var aggregate = new TestAggregate<int>(() =>
        {
            calls++;
            return new ReadOnlyListIterator<int>([1, 2]);
        });

        using var first = aggregate.GetEnumerator();
        using var second = aggregate.GetEnumerator();

        Assert.Equal(2, calls);
        Assert.NotSame(first, second);
        Assert.Throws<InvalidOperationException>(() => first.Current);
        Assert.Throws<InvalidOperationException>(() => second.Current);
        Assert.True(first.MoveNext());
        Assert.True(first.MoveNext());
        Assert.True(second.MoveNext());
        Assert.Equal(2, first.Current);
        Assert.Equal(1, second.Current);
    }

    /// <summary>
    /// Verifies that generic and non-generic consumers see the same ordered elements.
    /// </summary>
    [Fact]
    public void GetEnumerator_SupportsGenericAndNonGenericEnumeration()
    {
        var aggregate = CreateAggregate(3, 1, 3);
        IEnumerable<int> generic = aggregate;
        IEnumerable nonGeneric = aggregate;

        Assert.Equal(new[] { 3, 1, 3 }, generic.ToArray());
        Assert.Equal(new[] { 3, 1, 3 }, nonGeneric.Cast<int>().ToArray());
        Assert.Equal(new[] { 3, 1, 3 }, generic.ToArray());
    }

    /// <summary>
    /// Verifies that nested loops do not share cursor state.
    /// </summary>
    [Fact]
    public void Foreach_NestedEnumerations_VisitEveryPair()
    {
        var aggregate = CreateAggregate(1, 2);
        var pairs = new List<(int, int)>();

        foreach (var first in aggregate)
        {
            foreach (var second in aggregate)
            {
                pairs.Add((first, second));
            }
        }

        Assert.Equal(new[] { (1, 1), (1, 2), (2, 1), (2, 2) }, pairs);
    }

    /// <summary>
    /// Verifies compatibility with standard sequence operators.
    /// </summary>
    [Fact]
    public void Aggregate_SupportsLinq_AndCovariantEnumeration()
    {
        var aggregate = new TestAggregate<string>(() =>
            new ReadOnlyListIterator<string>(["one", "three", "two"]));
        IEnumerable<object> objects = aggregate;

        Assert.Equal(new[] { 3, 5, 3 }, objects.Select(value => value.ToString()!.Length).ToArray());
    }

    /// <summary>
    /// Verifies that foreach disposes its cursor when traversal completes, including an empty aggregate.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Foreach_DisposesIterator_AfterCompletion(bool empty)
    {
        var iterator = new TrackingIterator(empty);
        var aggregate = new TestAggregate<int>(() => iterator);
        var visited = new List<int>();

        foreach (var item in aggregate)
        {
            visited.Add(item);
        }

        Assert.Equal(empty ? Array.Empty<int>() : new[] { 1 }, visited);
        Assert.Equal(1, iterator.DisposeCalls);
    }

    /// <summary>
    /// Verifies that breaking out of a loop still disposes its cursor.
    /// </summary>
    [Fact]
    public void Foreach_DisposesIterator_WhenTheLoopBreaks()
    {
        var iterator = new TrackingIterator(false);
        var aggregate = new TestAggregate<int>(() => iterator);

        foreach (var item in aggregate)
        {
            Assert.Equal(1, item);
            break;
        }

        Assert.Equal(1, iterator.DisposeCalls);
    }

    /// <summary>
    /// Verifies disposal during exception unwinding without replacing the original exception.
    /// </summary>
    [Fact]
    public void Foreach_DisposesIterator_WhenTheLoopBodyThrows()
    {
        var iterator = new TrackingIterator(false);
        var aggregate = new TestAggregate<int>(() => iterator);
        var expected = new InvalidOperationException("Consumer failed.");

        var actual = Assert.Throws<InvalidOperationException>(() =>
        {
            foreach (var _ in aggregate)
            {
                throw expected;
            }
        });

        Assert.Same(expected, actual);
        Assert.Equal(1, iterator.DisposeCalls);
    }

    /// <summary>
    /// Verifies that a broken factory fails explicitly for both enumeration entry points.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void GetEnumerator_Throws_WhenFactoryReturnsNull(bool nonGeneric)
    {
        var aggregate = new TestAggregate<int>(() => null!);

        Assert.Throws<InvalidOperationException>(() =>
            nonGeneric ? ((IEnumerable)aggregate).GetEnumerator() : aggregate.GetEnumerator());
    }

    /// <summary>
    /// Verifies that factory failures reach the consumer without wrapping.
    /// </summary>
    [Fact]
    public void GetEnumerator_PropagatesOriginalFactoryException()
    {
        var expected = new InvalidOperationException("Factory failed.");
        var aggregate = new TestAggregate<int>(() => throw expected);

        var actual = Assert.Throws<InvalidOperationException>(aggregate.GetEnumerator);

        Assert.Same(expected, actual);
    }

    private static TestAggregate<int> CreateAggregate(params int[] items)
    {
        return new TestAggregate<int>(() => new ReadOnlyListIterator<int>(items));
    }

    private sealed class TestAggregate<T> : Aggregate<T>
    {
        private readonly Func<IEnumerator<T>> _factory;

        public TestAggregate(Func<IEnumerator<T>> factory)
        {
            _factory = factory;
        }

        public override IEnumerator<T> CreateIterator()
        {
            return _factory();
        }
    }

    private sealed class TrackingIterator : Iterator<int>
    {
        private readonly bool _empty;
        private bool _visited;

        public TrackingIterator(bool empty)
        {
            _empty = empty;
        }

        public int DisposeCalls { get; private set; }

        protected override bool MoveNextCore(out int current)
        {
            current = 1;
            if (_empty || _visited)
            {
                return false;
            }

            _visited = true;
            return true;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeCalls++;
            }

            base.Dispose(disposing);
        }
    }
}
