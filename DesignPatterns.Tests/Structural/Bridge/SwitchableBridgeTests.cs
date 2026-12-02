using System.Collections.Concurrent;
using DesignPatterns.Structural;

namespace DesignPatterns.Tests.Structural;

/// <summary>
/// Tests for <see cref="SwitchableBridge{TImplementor}"/>.
/// </summary>
/// <remarks>
/// Every test creates its own abstractions and implementors and none of them keeps static state, so the tests are
/// independent of each other and of the test execution order. Tests that need a switch to be in progress while they
/// make assertions hold the switch open by blocking <c>OnSwitching</c> on an event; every wait for a signal uses a
/// generous timeout, so that a failure is reported instead of hanging the test run.
/// </remarks>
public class SwitchableBridgeTests
{
    private const int ConcurrentThreadCount = 16;
    private const int OperationsPerThread = 1000;

    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan BlockedCheckDelay = TimeSpan.FromMilliseconds(200);

    /// <summary>
    /// Verifies that the constructor rejects a missing implementor and reports the offending parameter.
    /// </summary>
    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenImplementorIsNull()
    {
        Assert.Throws<ArgumentNullException>("implementor", () => new Logger(null!));
    }

    /// <summary>
    /// Verifies that the abstraction initially uses the implementor it was created with.
    /// </summary>
    [Fact]
    public void Implementor_ReturnsTheInstanceGivenToTheConstructor_UntilItIsSwitched()
    {
        var first = new RecordingSink("first");

        var logger = new Logger(first);

        Assert.Same(first, logger.CurrentSink);
    }

    /// <summary>
    /// Verifies that the implementor passed to the constructor does not go through <c>OnSwitching</c>.
    /// </summary>
    [Fact]
    public void Constructor_DoesNotInvokeOnSwitching()
    {
        var logger = new Logger(new RecordingSink("first"));

        Assert.Empty(logger.SwitchingCalls);
    }

    /// <summary>
    /// Verifies that switching to a missing implementor is rejected, reports the offending parameter and leaves the
    /// abstraction untouched.
    /// </summary>
    [Fact]
    public void SwitchImplementor_ThrowsArgumentNullException_WhenImplementorIsNull()
    {
        var first = new RecordingSink("first");
        var logger = new Logger(first);

        Assert.Throws<ArgumentNullException>("implementor", () => logger.UseSink(null!));

        Assert.Same(first, logger.CurrentSink);
        Assert.Empty(logger.SwitchingCalls);
    }

    /// <summary>
    /// Verifies that operations before the switch reach the old implementor and operations after the switch reach
    /// the new one.
    /// </summary>
    [Fact]
    public void SwitchImplementor_RoutesSubsequentOperations_ToTheNewImplementor()
    {
        var first = new RecordingSink("first");
        var second = new RecordingSink("second");
        var logger = new Logger(first);

        logger.Log("before");
        logger.UseSink(second);
        logger.Log("after");

        Assert.Same(second, logger.CurrentSink);
        Assert.Equal(["before"], first.Messages);
        Assert.Equal(["after"], second.Messages);
    }

    /// <summary>
    /// Verifies that switching the implementor does not recreate the abstraction or reset its own state.
    /// </summary>
    [Fact]
    public void SwitchImplementor_PreservesStateOfTheAbstraction()
    {
        var logger = new Logger(new RecordingSink("first"));
        logger.Log("one");
        logger.Log("two");

        logger.UseSink(new RecordingSink("second"));
        logger.Log("three");

        Assert.Equal(3, logger.LoggedCount);
    }

    /// <summary>
    /// Verifies that an implementor that was used before can be switched back in.
    /// </summary>
    [Fact]
    public void SwitchImplementor_AllowsSwitchingBackToAPreviousImplementor()
    {
        var first = new RecordingSink("first");
        var second = new RecordingSink("second");
        var logger = new Logger(first);

        logger.UseSink(second);
        logger.UseSink(first);
        logger.Log("again");

        Assert.Same(first, logger.CurrentSink);
        Assert.Equal(["again"], first.Messages);
        Assert.Empty(second.Messages);
        Assert.Equal(2, logger.SwitchingCalls.Count);
    }

    /// <summary>
    /// Verifies that switching to the implementor that is already in use does nothing and does not call
    /// <c>OnSwitching</c>.
    /// </summary>
    [Fact]
    public void SwitchImplementor_DoesNothing_WhenImplementorIsTheCurrentOne()
    {
        var first = new RecordingSink("first");
        var second = new RecordingSink("second");
        var logger = new Logger(first);

        logger.UseSink(first);

        Assert.Same(first, logger.CurrentSink);
        Assert.Empty(logger.SwitchingCalls);

        logger.UseSink(second);
        logger.UseSink(second);

        Assert.Same(second, logger.CurrentSink);
        Assert.Single(logger.SwitchingCalls);
    }

    /// <summary>
    /// Verifies that <c>OnSwitching</c> is called once for every switch to a different implementor and receives the
    /// implementor in use together with the one that replaces it.
    /// </summary>
    [Fact]
    public void OnSwitching_ReceivesOldAndNewImplementor_OncePerSwitch()
    {
        var first = new RecordingSink("first");
        var second = new RecordingSink("second");
        var third = new RecordingSink("third");
        var logger = new Logger(first);

        logger.UseSink(second);
        logger.UseSink(third);

        Assert.Equal(2, logger.SwitchingCalls.Count);
        Assert.Same(first, logger.SwitchingCalls[0].Old);
        Assert.Same(second, logger.SwitchingCalls[0].New);
        Assert.Same(second, logger.SwitchingCalls[1].Old);
        Assert.Same(third, logger.SwitchingCalls[1].New);
    }

    /// <summary>
    /// Verifies that <c>OnSwitching</c> runs before the new implementor is published, so the abstraction still uses
    /// the old implementor while the hook runs and the new one afterwards.
    /// </summary>
    [Fact]
    public void OnSwitching_RunsBeforeTheNewImplementorIsPublished()
    {
        var first = new RecordingSink("first");
        var second = new RecordingSink("second");
        var logger = new Logger(first);
        ISink? currentDuringHook = null;
        logger.OnSwitchingHandler = (_, _) => currentDuringHook = logger.CurrentSink;

        logger.UseSink(second);

        Assert.Same(first, currentDuringHook);
        Assert.Same(second, logger.CurrentSink);
    }

    /// <summary>
    /// Verifies that a failure in <c>OnSwitching</c> rejects the switch: the exception reaches the caller unchanged
    /// and the abstraction keeps using the old implementor.
    /// </summary>
    [Fact]
    public void SwitchImplementor_KeepsCurrentImplementor_WhenOnSwitchingThrows()
    {
        var first = new RecordingSink("first");
        var second = new RecordingSink("second");
        var logger = new Logger(first);
        var failure = new NotSupportedException("rejected");
        logger.OnSwitchingHandler = (_, _) => throw failure;

        var thrown = Assert.Throws<NotSupportedException>(() => logger.UseSink(second));

        Assert.Same(failure, thrown);
        Assert.Same(first, logger.CurrentSink);

        logger.Log("still first");

        Assert.Equal(["still first"], first.Messages);
        Assert.Empty(second.Messages);
    }

    /// <summary>
    /// Verifies that a rejected switch does not affect later switches, which start from the implementor that was
    /// kept.
    /// </summary>
    [Fact]
    public void SwitchImplementor_Succeeds_AfterOnSwitchingRejectedAnEarlierSwitch()
    {
        var first = new RecordingSink("first");
        var second = new RecordingSink("second");
        var third = new RecordingSink("third");
        var logger = new Logger(first)
        {
            OnSwitchingHandler = (_, _) => throw new NotSupportedException("rejected")
        };
        Assert.Throws<NotSupportedException>(() => logger.UseSink(second));
        logger.OnSwitchingHandler = null;

        logger.UseSink(third);

        Assert.Same(third, logger.CurrentSink);
        Assert.Equal(2, logger.SwitchingCalls.Count);
        Assert.Same(first, logger.SwitchingCalls[1].Old);
        Assert.Same(third, logger.SwitchingCalls[1].New);
    }

    /// <summary>
    /// Verifies that switching from inside <c>OnSwitching</c> is rejected with an
    /// <see cref="InvalidOperationException"/> and, because the hook fails, abandons the running switch.
    /// </summary>
    [Fact]
    public void SwitchImplementor_ThrowsInvalidOperationException_WhenCalledFromOnSwitching()
    {
        var first = new RecordingSink("first");
        var logger = new Logger(first);
        logger.OnSwitchingHandler = (_, _) => logger.UseSink(new RecordingSink("nested"));

        Assert.Throws<InvalidOperationException>(() => logger.UseSink(new RecordingSink("second")));

        Assert.Same(first, logger.CurrentSink);
    }

    /// <summary>
    /// Verifies that the rejection of a switch from inside <c>OnSwitching</c> does not leave the abstraction unable
    /// to switch: the next switch from outside the hook works.
    /// </summary>
    [Fact]
    public void SwitchImplementor_Succeeds_AfterAReentrantSwitchWasRejected()
    {
        var second = new RecordingSink("second");
        var logger = new Logger(new RecordingSink("first"));
        logger.OnSwitchingHandler = (_, _) => logger.UseSink(new RecordingSink("nested"));
        Assert.Throws<InvalidOperationException>(() => logger.UseSink(new RecordingSink("rejected")));
        logger.OnSwitchingHandler = null;

        logger.UseSink(second);

        Assert.Same(second, logger.CurrentSink);
    }

    /// <summary>
    /// Verifies that a hook which handles the rejection of switches it attempts itself does not disturb the running
    /// switch: every attempt is rejected, and the running switch is still completed.
    /// </summary>
    [Fact]
    public void SwitchImplementor_CompletesRunningSwitch_WhenOnSwitchingHandlesRejectedReentrantCalls()
    {
        var second = new RecordingSink("second");
        var logger = new Logger(new RecordingSink("first"));
        var rejectedAttempts = 0;
        logger.OnSwitchingHandler = (_, _) =>
        {
            Assert.Throws<InvalidOperationException>(() => logger.UseSink(new RecordingSink("nested-1")));
            Assert.Throws<InvalidOperationException>(() => logger.UseSink(new RecordingSink("nested-2")));
            rejectedAttempts += 2;
        };

        logger.UseSink(second);

        Assert.Equal(2, rejectedAttempts);
        Assert.Same(second, logger.CurrentSink);
        Assert.Single(logger.SwitchingCalls);
    }

    /// <summary>
    /// Verifies that a switch that is requested while another thread is running <c>OnSwitching</c> waits for that
    /// switch to finish, and then starts from the implementor it published.
    /// </summary>
    [Fact]
    public async Task SwitchImplementor_WaitsForRunningSwitch_WhenCalledFromAnotherThread()
    {
        var first = new RecordingSink("first");
        var second = new RecordingSink("second");
        var third = new RecordingSink("third");
        var logger = new Logger(first);
        using var hookEntered = new ManualResetEventSlim();
        using var releaseHook = new ManualResetEventSlim();
        logger.OnSwitchingHandler = (_, _) =>
        {
            hookEntered.Set();
            releaseHook.Wait(WaitTimeout);
        };

        var runningSwitch = Task.Run(() => logger.UseSink(second));
        Assert.True(hookEntered.Wait(WaitTimeout));
        var waitingSwitch = Task.Run(() => logger.UseSink(third));
        try
        {
            var finished = await Task.WhenAny(waitingSwitch, Task.Delay(BlockedCheckDelay));

            Assert.NotSame(waitingSwitch, finished);
            Assert.Single(logger.SwitchingCalls);
        }
        finally
        {
            releaseHook.Set();
        }

        await Task.WhenAll(runningSwitch, waitingSwitch).WaitAsync(WaitTimeout);

        Assert.Same(third, logger.CurrentSink);
        Assert.Equal(2, logger.SwitchingCalls.Count);
        Assert.Same(second, logger.SwitchingCalls[1].Old);
    }

    /// <summary>
    /// Verifies that operations are never blocked by a running switch: while <c>OnSwitching</c> is running on
    /// another thread they complete and still use the old implementor.
    /// </summary>
    [Fact]
    public async Task Implementor_IsReadableAndUsable_WhileSwitchIsRunning()
    {
        var first = new RecordingSink("first");
        var second = new RecordingSink("second");
        var logger = new Logger(first);
        using var hookEntered = new ManualResetEventSlim();
        using var releaseHook = new ManualResetEventSlim();
        logger.OnSwitchingHandler = (_, _) =>
        {
            hookEntered.Set();
            releaseHook.Wait(WaitTimeout);
        };

        var runningSwitch = Task.Run(() => logger.UseSink(second));
        Assert.True(hookEntered.Wait(WaitTimeout));
        try
        {
            var operation = Task.Run(() =>
            {
                logger.Log("during");
                return logger.CurrentSink;
            });

            var finished = await Task.WhenAny(operation, Task.Delay(WaitTimeout));

            Assert.Same(operation, finished);
            Assert.Same(first, await operation);
        }
        finally
        {
            releaseHook.Set();
        }

        await runningSwitch.WaitAsync(WaitTimeout);

        Assert.Equal(["during"], first.Messages);
        Assert.Same(second, logger.CurrentSink);
    }

    /// <summary>
    /// Verifies that abstractions created with the same implementor switch independently of each other.
    /// </summary>
    [Fact]
    public void Instances_SwitchIndependently_WhenCreatedWithTheSameImplementor()
    {
        var shared = new RecordingSink("shared");
        var other = new RecordingSink("other");
        var switched = new Logger(shared);
        var untouched = new Logger(shared);

        switched.UseSink(other);

        Assert.Same(other, switched.CurrentSink);
        Assert.Same(shared, untouched.CurrentSink);
        Assert.Empty(untouched.SwitchingCalls);
    }

    /// <summary>
    /// Verifies that switches requested from multiple threads at the same time never run <c>OnSwitching</c>
    /// concurrently and form a chain, in which the new implementor of each switch is the old implementor of the next
    /// one, that ends with the implementor in use.
    /// </summary>
    [Fact]
    public void SwitchImplementor_SerializesSwitches_WhenCalledConcurrently()
    {
        var initial = new RecordingSink("initial");
        var targets = Enumerable.Range(0, ConcurrentThreadCount)
            .Select(index => new RecordingSink($"target-{index}"))
            .ToArray();
        var logger = new Logger(initial);
        var running = 0;
        var overlaps = 0;
        logger.OnSwitchingHandler = (_, _) =>
        {
            if (Interlocked.Increment(ref running) > 1)
            {
                Interlocked.Increment(ref overlaps);
            }

            Thread.Sleep(1);
            Interlocked.Decrement(ref running);
        };

        RunConcurrently(index => logger.UseSink(targets[index]));

        var calls = logger.SwitchingCalls;
        Assert.Equal(0, overlaps);
        Assert.Equal(ConcurrentThreadCount, calls.Count);
        Assert.Same(initial, calls[0].Old);
        for (var i = 1; i < calls.Count; i++)
        {
            Assert.Same(calls[i - 1].New, calls[i].Old);
        }

        Assert.Same(calls[^1].New, logger.CurrentSink);
        Assert.Equal(targets.Length, calls.Select(call => call.New).Distinct().Count());
    }

    /// <summary>
    /// Verifies that operations running on some threads while other threads keep switching the implementor always
    /// reach a valid implementor: every operation is delivered to exactly one implementor and none gets lost.
    /// </summary>
    [Fact]
    public void Operations_UseAValidImplementor_WhileImplementorIsSwitchedConcurrently()
    {
        var sinks = Enumerable.Range(0, 4)
            .Select(index => new RecordingSink($"sink-{index}"))
            .ToArray();
        var logger = new Logger(sinks[0]);

        RunConcurrently(index =>
        {
            for (var i = 0; i < OperationsPerThread; i++)
            {
                if (index % 2 == 0)
                {
                    logger.Log("message");
                }
                else
                {
                    logger.UseSink(sinks[(index + i) % sinks.Length]);
                }
            }
        });

        var expected = ConcurrentThreadCount / 2 * OperationsPerThread;
        Assert.Equal(expected, logger.LoggedCount);
        Assert.Equal(expected, sinks.Sum(sink => sink.Messages.Count));
        Assert.Contains(logger.CurrentSink, sinks);
    }

    private static void RunConcurrently(Action<int> action)
    {
        var failures = new Exception?[ConcurrentThreadCount];
        using var startSignal = new Barrier(ConcurrentThreadCount);

        var threads = Enumerable.Range(0, ConcurrentThreadCount)
            .Select(index => new Thread(() =>
            {
                try
                {
                    startSignal.SignalAndWait();
                    action(index);
                }
                catch (Exception exception)
                {
                    failures[index] = exception;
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

        Assert.All(failures, failure => Assert.Null(failure));
    }

    private interface ISink
    {
        void Write(string message);
    }

    private sealed class RecordingSink : ISink
    {
        private readonly ConcurrentQueue<string> _messages = new();
        private readonly string _name;

        public RecordingSink(string name)
        {
            _name = name;
        }

        public IReadOnlyCollection<string> Messages
        {
            get { return _messages; }
        }

        public void Write(string message)
        {
            _messages.Enqueue(message);
        }

        public override string ToString()
        {
            return _name;
        }
    }

    private sealed class Logger : SwitchableBridge<ISink>
    {
        private int _loggedCount;

        public Logger(ISink sink)
            : base(sink)
        {
        }

        public ISink CurrentSink
        {
            get { return Implementor; }
        }

        public int LoggedCount
        {
            get { return Volatile.Read(ref _loggedCount); }
        }

        public List<(ISink Old, ISink New)> SwitchingCalls { get; } = [];

        public Action<ISink, ISink>? OnSwitchingHandler { get; set; }

        public void Log(string message)
        {
            var sink = Implementor;
            Interlocked.Increment(ref _loggedCount);
            sink.Write(message);
        }

        public void UseSink(ISink sink)
        {
            SwitchImplementor(sink);
        }

        protected override void OnSwitching(ISink oldImplementor, ISink newImplementor)
        {
            SwitchingCalls.Add((oldImplementor, newImplementor));
            OnSwitchingHandler?.Invoke(oldImplementor, newImplementor);
        }
    }
}
