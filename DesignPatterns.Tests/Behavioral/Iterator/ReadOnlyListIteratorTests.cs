using System.Collections;
using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for forward and reverse list traversal.
/// </summary>
public class ReadOnlyListIteratorTests
{
    /// <summary>
    /// Verifies immediate validation of the source list.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Constructor_RejectsNullList(bool reverse)
    {
        Assert.Throws<ArgumentNullException>("items", () => new ReadOnlyListIterator<int>(null!, reverse));
    }

    /// <summary>
    /// Verifies index order in both directions, including duplicate and default values.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MoveNext_VisitsEveryElement_InTheRequestedOrder(bool reverse)
    {
        var items = new[] { 0, 2, 2, -1 };
        using var iterator = new ReadOnlyListIterator<int>(items, reverse);

        var actual = ReadRemaining(iterator);

        Assert.Equal(reverse ? items.Reverse().ToArray() : items, actual);
        Assert.False(iterator.MoveNext());
        Assert.Throws<InvalidOperationException>(() => iterator.Current);
    }

    /// <summary>
    /// Verifies empty lists complete immediately and can be reset in either direction.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MoveNext_HandlesEmptyList(bool reverse)
    {
        using var iterator = new ReadOnlyListIterator<int>([], reverse);

        Assert.False(iterator.MoveNext());
        Assert.False(iterator.MoveNext());
        Assert.Throws<InvalidOperationException>(() => ((IEnumerator)iterator).Current);
        iterator.Reset();
        Assert.False(iterator.MoveNext());
    }

    /// <summary>
    /// Verifies a one-element list is visited exactly once in either direction.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MoveNext_HandlesSingleElementList(bool reverse)
    {
        using var iterator = new ReadOnlyListIterator<int>([42], reverse);

        Assert.True(iterator.MoveNext());
        Assert.Equal(42, iterator.Current);
        Assert.Equal(42, ((IEnumerator)iterator).Current);
        Assert.False(iterator.MoveNext());
    }

    /// <summary>
    /// Verifies that null elements are valid data rather than completion markers.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Current_PreservesNullElements(bool reverse)
    {
        string?[] items = [null, "middle", null];
        using var iterator = new ReadOnlyListIterator<string?>(items, reverse);

        Assert.True(iterator.MoveNext());
        Assert.Null(iterator.Current);
        Assert.Null(((IEnumerator)iterator).Current);
        Assert.True(iterator.MoveNext());
        Assert.Equal("middle", iterator.Current);
        Assert.True(iterator.MoveNext());
        Assert.Null(iterator.Current);
        Assert.False(iterator.MoveNext());
    }

    /// <summary>
    /// Verifies that iterators over shared storage have independent positions and directions.
    /// </summary>
    [Fact]
    public void MoveNext_DoesNotAdvanceOtherIterators()
    {
        var items = new[] { 1, 2, 3 };
        using var forward = new ReadOnlyListIterator<int>(items);
        using var reverse = new ReadOnlyListIterator<int>(items, reverse: true);

        Assert.True(forward.MoveNext());
        Assert.True(forward.MoveNext());
        Assert.True(reverse.MoveNext());
        Assert.Equal(2, forward.Current);
        Assert.Equal(3, reverse.Current);
        Assert.True(reverse.MoveNext());
        Assert.Equal(2, reverse.Current);
        Assert.Equal(new[] { 3 }, ReadRemaining(forward));
        Assert.Equal(new[] { 1 }, ReadRemaining(reverse));
    }

    /// <summary>
    /// Verifies reset discards the old position and observes list changes between traversals.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Reset_ObservesSourceChanges_BetweenCompletedTraversals(bool reverse)
    {
        var items = new List<int> { 1, 2 };
        using var iterator = new ReadOnlyListIterator<int>(items, reverse);
        Assert.Equal(reverse ? new[] { 2, 1 } : new[] { 1, 2 }, ReadRemaining(iterator));
        items.Clear();
        items.AddRange([4, 5, 6]);

        Assert.False(iterator.MoveNext());
        iterator.Reset();

        Assert.Throws<InvalidOperationException>(() => iterator.Current);
        Assert.Equal(reverse ? new[] { 6, 5, 4 } : new[] { 4, 5, 6 }, ReadRemaining(iterator));
    }

    /// <summary>
    /// Verifies that resetting an active iterator restarts the selected traversal order.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Reset_RestartsAnActiveIterator(bool reverse)
    {
        using var iterator = new ReadOnlyListIterator<int>([1, 2], reverse);
        Assert.True(iterator.MoveNext());

        iterator.Reset();

        Assert.Throws<InvalidOperationException>(() => iterator.Current);
        Assert.Equal(reverse ? new[] { 2, 1 } : new[] { 1, 2 }, ReadRemaining(iterator));
    }

    /// <summary>
    /// Verifies that traversal returns original objects and disposal does not take ownership of storage or elements.
    /// </summary>
    [Fact]
    public void Dispose_DoesNotDisposeSourceOrElements()
    {
        using var element = new DisposableElement();
        using var items = new DisposableList<DisposableElement> { element, element };
        var iterator = new ReadOnlyListIterator<DisposableElement>(items);
        Assert.True(iterator.MoveNext());
        Assert.Same(element, iterator.Current);
        Assert.True(iterator.MoveNext());
        Assert.Same(element, iterator.Current);

        iterator.Dispose();

        Assert.False(items.IsDisposed);
        Assert.False(element.IsDisposed);
        Assert.Equal(2, items.Count);
    }

    /// <summary>
    /// Verifies that construction and current reads never fetch additional elements.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Current_IsCached_AndElementsAreReadOnlyWhenAdvancing(bool reverse)
    {
        var items = new FailingList();
        using var iterator = new ReadOnlyListIterator<int>(items, reverse);
        Assert.Equal(0, items.IndexReads);

        Assert.True(iterator.MoveNext());
        Assert.Equal(reverse ? 20 : 10, iterator.Current);
        Assert.Equal(reverse ? 20 : 10, iterator.Current);
        Assert.Equal(1, items.IndexReads);
    }

    /// <summary>
    /// Verifies that source failures propagate unchanged without skipping the failed element on retry.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MoveNext_PropagatesIndexerFailure_AndCanRetry(bool reverse)
    {
        var items = new FailingList();
        using var iterator = new ReadOnlyListIterator<int>(items, reverse);
        Assert.True(iterator.MoveNext());
        var expected = new InvalidOperationException("Source failed.");
        items.Failure = expected;

        var actual = Assert.Throws<InvalidOperationException>(() => iterator.MoveNext());

        Assert.Same(expected, actual);
        Assert.Throws<InvalidOperationException>(() => iterator.Current);
        items.Failure = null;
        Assert.True(iterator.MoveNext());
        Assert.Equal(reverse ? 10 : 20, iterator.Current);
        Assert.False(iterator.MoveNext());
    }

    private static List<T> ReadRemaining<T>(IEnumerator<T> iterator)
    {
        var items = new List<T>();
        while (iterator.MoveNext())
        {
            items.Add(iterator.Current);
        }

        return items;
    }

    private sealed class DisposableElement : IDisposable
    {
        public bool IsDisposed { get; private set; }

        public void Dispose()
        {
            IsDisposed = true;
        }
    }

    private sealed class DisposableList<T> : List<T>, IDisposable
    {
        public bool IsDisposed { get; private set; }

        public void Dispose()
        {
            IsDisposed = true;
        }
    }

    private sealed class FailingList : IReadOnlyList<int>
    {
        public int IndexReads { get; private set; }
        public Exception? Failure { get; set; }

        public int Count
        {
            get { return 2; }
        }

        public int this[int index]
        {
            get
            {
                IndexReads++;
                if (Failure != null)
                {
                    throw Failure;
                }

                return (index + 1) * 10;
            }
        }

        public IEnumerator<int> GetEnumerator()
        {
            throw new NotSupportedException();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
