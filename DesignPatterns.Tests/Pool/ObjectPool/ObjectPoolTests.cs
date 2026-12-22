using System.Text;
using DesignPatterns.Pool;

namespace DesignPatterns.Tests.Pool;

/// <summary>Tests object ownership, callback behavior and cache limits.</summary>
public class ObjectPoolTests
{
    /// <summary>Rejects invalid constructor arguments.</summary>
    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>("factory", () => new ObjectPool<object>(null!));
        Assert.Throws<ArgumentOutOfRangeException>("maxCapacity",
            () => new ObjectPool<object>(() => new object(), maxCapacity: -1));
    }

    /// <summary>Creates items only on misses and resets them before reuse.</summary>
    [Fact]
    public void Get_UsesFactoryOnlyWhenEmpty()
    {
        var calls = 0;
        var pool = new ObjectPool<StringBuilder>(() => new StringBuilder().Append(++calls), b => b.Clear());
        Assert.Equal(32, pool.MaxCapacity);
        Assert.Equal(0, calls);
        var first = pool.Get();
        Assert.Equal("1", first.ToString());
        Assert.Equal(0, pool.Count);
        pool.Release(first);
        Assert.Equal(1, pool.Count);
        var reused = pool.Get();
        Assert.Same(first, reused);
        Assert.Equal(0, reused.Length);
        Assert.Equal(1, calls);
        Assert.Equal("2", pool.Get().ToString());
    }

    /// <summary>Resets even discarded items and never evicts an idle item to accept another.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Release_RespectsCapacity(int capacity)
    {
        var resets = 0;
        var pool = new ObjectPool<object>(() => new object(), item =>
        {
            resets++;
            return item;
        }, capacity);
        var first = pool.Get();
        var second = pool.Get();
        pool.Release(first);
        pool.Release(second);
        Assert.Equal(2, resets);
        Assert.Equal(capacity, pool.Count);
        var next = pool.Get();
        Assert.Equal(capacity == 1, ReferenceEquals(first, next));
        Assert.NotSame(second, next);
        Assert.Equal(0, pool.Count);
    }

    /// <summary>Clearing discards only idle items and leaves outstanding borrows intact.</summary>
    [Fact]
    public void Clear_PreservesOutstandingBorrow()
    {
        var pool = new ObjectPool<StringBuilder>(() => new StringBuilder(), b => b.Clear());
        var borrowed = pool.Get().Append("active");
        var idle = pool.Get();
        pool.Release(idle);
        pool.Clear();
        Assert.Equal(0, pool.Count);
        Assert.NotSame(idle, pool.Get());
        Assert.Equal("active", borrowed.ToString());
        pool.Release(borrowed);
        Assert.Same(borrowed, pool.Get());
    }

    /// <summary>The result of reset, not its input, is cached.</summary>
    [Fact]
    public void Release_CachesReplacementReference()
    {
        var replacement = new object();
        var pool = new ObjectPool<object>(() => new object(), _ => replacement);
        pool.Release(pool.Get());
        Assert.Same(replacement, pool.Get());
    }

    /// <summary>Reset can replace a value with its default value.</summary>
    [Fact]
    public void Release_CachesResetValue()
    {
        var pool = new ObjectPool<int>(() => 42, value => value - 42);
        var value = pool.Get();
        Assert.Equal(42, value);
        pool.Release(value);
        Assert.Equal(0, pool.Get());
    }

    /// <summary>Null references and empty nullable values are rejected on both paths.</summary>
    [Fact]
    public void NullItems_AreNeverCached()
    {
        var references = new ObjectPool<string?>(() => null);
        Assert.Throws<InvalidOperationException>(() => references.Get());
        Assert.Throws<ArgumentNullException>("item", () => references.Release(null));
        Assert.Equal(0, references.Count);
        var values = new ObjectPool<int?>(() => null);
        Assert.Throws<InvalidOperationException>(() => values.Get());
        Assert.Throws<ArgumentNullException>("item", () => values.Release(null));
        values.Release(42);
        Assert.Equal(42, values.Get());
    }

    /// <summary>Invalid reset results are rejected even when caching is disabled.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Release_RejectsNullResetResult(int capacity)
    {
        var pool = new ObjectPool<int?>(() => 42, _ => null, capacity);
        Assert.Throws<InvalidOperationException>(() => pool.Release(42));
        Assert.Equal(0, pool.Count);
        Assert.Equal(42, pool.Get());
    }

    /// <summary>Factory and reset exceptions propagate unchanged and allow retry.</summary>
    [Fact]
    public void CallbackFailures_DoNotPublishItemsOrPreventRetry()
    {
        var failure = new FormatException();
        var calls = 0;
        var resets = 0;
        var pool = new ObjectPool<object>(() => calls++ == 0 ? throw failure : new object(), item =>
        {
            if (resets++ == 0)
            {
                throw failure;
            }

            return item;
        });
        Assert.Same(failure, Assert.Throws<FormatException>(() => pool.Get()));
        var item = pool.Get();
        Assert.Same(failure, Assert.Throws<FormatException>(() => pool.Release(item)));
        Assert.Equal(0, pool.Count);
        Assert.NotSame(item, pool.Get());
        pool.Release(item);
        Assert.Same(item, pool.Get());
    }

    /// <summary>Clear can drop idle items while a cache miss is creating a new borrow.</summary>
    [Fact]
    public async Task Clear_DoesNotBlockOnFactoryOrInvalidateItsResult()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var resume = new ManualResetEventSlim();
        var item = new object();
        var pool = new ObjectPool<object>(() =>
        {
            entered.SetResult();
            Assert.True(resume.Wait(TimeSpan.FromSeconds(10)));
            return item;
        });
        var pending = Task.Run(pool.Get);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        try
        {
            pool.Release(new object());
            Assert.Equal(1, pool.Count);
            pool.Clear();
            Assert.Equal(0, pool.Count);
        }
        finally
        {
            resume.Set();
        }

        Assert.Same(item, await pending);
        pool.Release(item);
        Assert.Same(item, pool.Get());
    }

    /// <summary>Clear invalidates the blocked return but accepts a later one before the first reset finishes.</summary>
    [Fact]
    public async Task Clear_DiscardsOnlyReturnsStartedBeforeClear()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var resume = new ManualResetEventSlim();
        var item = new object();
        var pool = new ObjectPool<object>(() => new object(), current =>
        {
            if (ReferenceEquals(item, current))
            {
                entered.SetResult();
                Assert.True(resume.Wait(TimeSpan.FromSeconds(10)));
            }

            return current;
        });
        var later = pool.Get();
        var pending = Task.Run(() => pool.Release(item));
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        try
        {
            pool.Clear();
            Assert.Equal(0, pool.Count);
            pool.Release(later);
            Assert.Equal(1, pool.Count);
        }
        finally
        {
            resume.Set();
        }

        await pending;
        Assert.Equal(1, pool.Count);
        Assert.Same(later, pool.Get());
    }

    /// <summary>Concurrent borrowers have exclusive access even when the cache is cleared.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ConcurrentBorrowers_NeverShareAnItem(bool clear)
    {
        var pool = new ObjectPool<Marker>(() => new Marker(), maxCapacity: 4);
        Parallel.For(0, 8, worker =>
        {
            for (var i = 0; i < 1000; i++)
            {
                var item = pool.Get();
                Assert.Equal(0, Interlocked.Exchange(ref item.InUse, 1));
                if (clear && worker == 0)
                {
                    pool.Clear();
                }

                Assert.InRange(pool.Count, 0, pool.MaxCapacity);
                Assert.Equal(1, Interlocked.Exchange(ref item.InUse, 0));
                pool.Release(item);
            }
        });
        Assert.InRange(pool.Count, 1, pool.MaxCapacity);
    }

    private sealed class Marker
    {
        public int InUse;
    }
}
