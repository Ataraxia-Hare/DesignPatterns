using System.Collections;
using DesignPatterns.Behavioral;

namespace DesignPatterns.Tests.Behavioral;

/// <summary>
/// Tests for shared iterator state, reset hooks and resource lifetime.
/// </summary>
public class IteratorTests
{
    /// <summary>
    /// Verifies that both current properties reject a cursor before its first successful move.
    /// </summary>
    [Fact]
    public void Current_Throws_BeforeTheFirstMove()
    {
        using var iterator = new ProbeIterator();

        Assert.Throws<InvalidOperationException>(() => iterator.Current);
        Assert.Throws<InvalidOperationException>(() => ((IEnumerator)iterator).Current);
        Assert.Equal(0, iterator.MoveCalls);
    }

    /// <summary>
    /// Verifies that current reads are stable and never advance the traversal.
    /// </summary>
    [Fact]
    public void Current_ReturnsTheSameElement_WithoutAdvancing()
    {
        using var iterator = new ProbeIterator();

        Assert.True(iterator.MoveNext());
        Assert.Equal("first", iterator.Current);
        Assert.Equal("first", iterator.Current);
        Assert.Equal("first", ((IEnumerator)iterator).Current);
        Assert.Equal(1, iterator.MoveCalls);
        Assert.True(iterator.MoveNext());
        Assert.Equal("second", iterator.Current);
    }

    /// <summary>
    /// Verifies that completion invalidates current and is not polled again.
    /// </summary>
    [Fact]
    public void MoveNext_RemainsCompleted_WithoutCallingTheHookAgain()
    {
        using var iterator = new ProbeIterator();

        Assert.True(iterator.MoveNext());
        Assert.True(iterator.MoveNext());
        Assert.False(iterator.MoveNext());
        Assert.False(iterator.MoveNext());
        Assert.False(iterator.MoveNext());

        Assert.Equal(3, iterator.MoveCalls);
        Assert.Throws<InvalidOperationException>(() => iterator.Current);
        Assert.Throws<InvalidOperationException>(() => ((IEnumerator)iterator).Current);
    }

    /// <summary>
    /// Verifies reset before traversal, in the middle and after completion.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void Reset_RestartsTraversal_AndInvalidatesCurrent(int moves)
    {
        using var iterator = new ProbeIterator();
        for (var index = 0; index < moves; index++)
        {
            iterator.MoveNext();
        }

        ((IEnumerator)iterator).Reset();

        Assert.Equal(1, iterator.ResetCalls);
        Assert.Throws<InvalidOperationException>(() => iterator.Current);
        Assert.True(iterator.MoveNext());
        Assert.Equal("first", iterator.Current);
        Assert.True(iterator.MoveNext());
        Assert.Equal("second", iterator.Current);
        Assert.False(iterator.MoveNext());
    }

    /// <summary>
    /// Verifies that a failing move invalidates stale current and propagates the original failure.
    /// </summary>
    [Fact]
    public void MoveNext_PropagatesFailure_AndAllowsRetryWhenTheHookRecovers()
    {
        using var iterator = new ProbeIterator();
        Assert.True(iterator.MoveNext());
        var expected = new InvalidOperationException("Traversal failed.");
        iterator.MoveFailure = expected;

        var actual = Assert.Throws<InvalidOperationException>(() => iterator.MoveNext());

        Assert.Same(expected, actual);
        Assert.Throws<InvalidOperationException>(() => iterator.Current);
        iterator.MoveFailure = null;
        Assert.True(iterator.MoveNext());
        Assert.Equal("second", iterator.Current);
    }

    /// <summary>
    /// Verifies that a reset failure leaves the base cursor state unchanged.
    /// </summary>
    [Fact]
    public void Reset_PropagatesFailure_WithoutInvalidatingCurrent()
    {
        using var iterator = new ProbeIterator();
        Assert.True(iterator.MoveNext());
        var expected = new InvalidOperationException("Reset failed.");
        iterator.ResetFailure = expected;

        var actual = Assert.Throws<InvalidOperationException>(() => iterator.Reset());

        Assert.Same(expected, actual);
        Assert.Equal("first", iterator.Current);
        iterator.ResetFailure = null;
        Assert.True(iterator.MoveNext());
        Assert.Equal("second", iterator.Current);
    }

    /// <summary>
    /// Verifies that a failed reset does not reopen a completed cursor.
    /// </summary>
    [Fact]
    public void Reset_PreservesCompletion_WhenTheHookFails()
    {
        using var iterator = new ProbeIterator();
        while (iterator.MoveNext())
        {
        }

        iterator.ResetFailure = new InvalidOperationException("Reset failed.");
        Assert.Throws<InvalidOperationException>(() => iterator.Reset());
        var moveCalls = iterator.MoveCalls;

        Assert.False(iterator.MoveNext());
        Assert.Equal(moveCalls, iterator.MoveCalls);
    }

    /// <summary>
    /// Verifies that algorithms without a reset hook report that limitation explicitly.
    /// </summary>
    [Fact]
    public void Reset_ThrowsNotSupported_ByDefault()
    {
        using var iterator = new ForwardOnlyIterator();
        Assert.True(iterator.MoveNext());

        Assert.Throws<NotSupportedException>(() => iterator.Reset());

        Assert.Equal(1, iterator.Current);
        Assert.False(iterator.MoveNext());
    }

    /// <summary>
    /// Verifies disposal from every cursor state and terminal rejection of subsequent operations.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public void Dispose_IsIdempotent_AndRejectsFurtherOperations(int moves)
    {
        var iterator = new ProbeIterator();
        for (var index = 0; index < moves; index++)
        {
            iterator.MoveNext();
        }

        iterator.Dispose();
        ((IDisposable)iterator).Dispose();

        Assert.Equal(1, iterator.DisposeCalls);
        Assert.Throws<ObjectDisposedException>(() => iterator.Current);
        Assert.Throws<ObjectDisposedException>(() => ((IEnumerator)iterator).Current);
        Assert.Throws<ObjectDisposedException>(() => iterator.MoveNext());
        Assert.Throws<ObjectDisposedException>(() => iterator.Reset());
        Assert.Equal(moves, iterator.MoveCalls);
        Assert.Equal(0, iterator.ResetCalls);
    }

    /// <summary>
    /// Verifies that reaching the end does not silently dispose resources needed for a reset.
    /// </summary>
    [Fact]
    public void MoveNext_DoesNotDispose_OnCompletion()
    {
        using var iterator = new ProbeIterator();
        while (iterator.MoveNext())
        {
        }

        Assert.Equal(0, iterator.DisposeCalls);
        iterator.Reset();
        Assert.True(iterator.MoveNext());
    }

    /// <summary>
    /// Verifies that disposal remains terminal even when derived cleanup fails.
    /// </summary>
    [Fact]
    public void Dispose_PropagatesFailure_WithoutCallingCleanupAgain()
    {
        var expected = new InvalidOperationException("Cleanup failed.");
        var iterator = new ProbeIterator { DisposeFailure = expected };

        var actual = Assert.Throws<InvalidOperationException>(() => iterator.Dispose());
        iterator.Dispose();

        Assert.Same(expected, actual);
        Assert.Equal(1, iterator.DisposeCalls);
        Assert.Throws<ObjectDisposedException>(() => iterator.MoveNext());
        Assert.Throws<ObjectDisposedException>(() => iterator.Reset());
        Assert.Throws<ObjectDisposedException>(() => iterator.Current);
    }

    private sealed class ProbeIterator : Iterator<string>
    {
        private int _index = -1;

        public int MoveCalls { get; private set; }
        public int ResetCalls { get; private set; }
        public int DisposeCalls { get; private set; }
        public Exception? MoveFailure { get; set; }
        public Exception? ResetFailure { get; set; }
        public Exception? DisposeFailure { get; set; }

        protected override bool MoveNextCore(out string current)
        {
            MoveCalls++;
            if (MoveFailure != null)
            {
                throw MoveFailure;
            }

            _index++;
            current = _index == 0 ? "first" : "second";
            return _index < 2;
        }

        protected override void ResetCore()
        {
            ResetCalls++;
            if (ResetFailure != null)
            {
                throw ResetFailure;
            }

            _index = -1;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeCalls++;
                if (DisposeFailure != null)
                {
                    throw DisposeFailure;
                }
            }

            base.Dispose(disposing);
        }
    }

    private sealed class ForwardOnlyIterator : Iterator<int>
    {
        private bool _visited;

        protected override bool MoveNextCore(out int current)
        {
            current = 1;
            if (_visited)
            {
                return false;
            }

            _visited = true;
            return true;
        }
    }
}
