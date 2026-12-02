using DesignPatterns.Structural;

namespace DesignPatterns.Tests.Structural;

/// <summary>
/// Tests for <see cref="VirtualProxy{TSubject}"/>.
/// </summary>
/// <remarks>
/// Every test creates its own proxy, which creates its own subject, so the tests are independent of each other and of
/// the test execution order.
/// </remarks>
public class VirtualProxyTests
{
    private const int ConcurrentThreadCount = 16;

    /// <summary>
    /// Verifies that constructing the proxy does not create the subject.
    /// </summary>
    [Fact]
    public void Constructor_DoesNotCreateSubject()
    {
        var proxy = new CounterProxy();

        Assert.False(proxy.IsSubjectCreated);
        Assert.Equal(0, proxy.CreateCalls);
    }

    /// <summary>
    /// Verifies that a member that the proxy answers without invoking the subject does not create the subject.
    /// </summary>
    [Fact]
    public void MemberNotForwarded_DoesNotCreateSubject()
    {
        var proxy = new CounterProxy();

        Assert.Equal(CounterProxy.CounterName, proxy.Name);
        Assert.False(proxy.IsSubjectCreated);
        Assert.Equal(0, proxy.CreateCalls);
    }

    /// <summary>
    /// Verifies that the first invocation creates the subject and forwards the operation to it.
    /// </summary>
    [Fact]
    public void Invoke_CreatesSubject_OnFirstInvocation()
    {
        var proxy = new CounterProxy();

        var count = proxy.Increment();

        Assert.Equal(1, count);
        Assert.True(proxy.IsSubjectCreated);
        Assert.Equal(1, proxy.CreateCalls);
    }

    /// <summary>
    /// Verifies that later invocations reuse the subject created by the first one.
    /// </summary>
    [Fact]
    public void Invoke_ReusesSubject_OnLaterInvocations()
    {
        var proxy = new CounterProxy();

        proxy.Increment();
        proxy.Increment();
        var count = proxy.Increment();

        Assert.Equal(3, count);
        Assert.Equal(1, proxy.Id);
        Assert.Equal(1, proxy.CreateCalls);
    }

    /// <summary>
    /// Verifies that the subject is created after <c>OnInvoking</c> and before the operation, and only by the first
    /// invocation.
    /// </summary>
    [Fact]
    public void Invoke_CreatesSubject_BetweenOnInvokingAndOperation()
    {
        var log = new List<string>();
        var proxy = new CounterProxy(log: log);

        proxy.Increment();
        proxy.Increment();

        Assert.Equal(
            new[]
            {
                "OnInvoking:Increment", "CreateSubject", "Counter.Increment", "OnInvoked:Increment",
                "OnInvoking:Increment", "Counter.Increment", "OnInvoked:Increment"
            },
            log);
    }

    /// <summary>
    /// Verifies that an operation denied by <c>OnInvoking</c> does not create the subject, and that an allowed
    /// operation still creates it afterward.
    /// </summary>
    [Fact]
    public void Invoke_DoesNotCreateSubject_WhenOperationIsDenied()
    {
        var proxy = new CounterProxy { DeniedOperation = nameof(ICounter.Increment) };

        Assert.Throws<UnauthorizedAccessException>(() => proxy.Increment());

        Assert.False(proxy.IsSubjectCreated);
        Assert.Equal(0, proxy.CreateCalls);

        Assert.Equal(1, proxy.Id);
        Assert.True(proxy.IsSubjectCreated);
    }

    /// <summary>
    /// Verifies that an exception thrown by <c>CreateSubject</c> is reported to <c>OnInvocationFailed</c> and
    /// propagated to the caller without creating the subject.
    /// </summary>
    [Fact]
    public void Invoke_CallsOnInvocationFailed_AndRethrows_WhenCreateSubjectThrows()
    {
        var log = new List<string>();
        var failure = new IOException("The disk is unavailable.");
        var proxy = new CounterProxy((_, _) => throw failure, log);

        var exception = Assert.Throws<IOException>(() => proxy.Increment());

        Assert.Same(failure, exception);
        Assert.Same(failure, proxy.ObservedFailure);
        Assert.False(proxy.IsSubjectCreated);
        Assert.Equal(new[] { "OnInvoking:Increment", "CreateSubject", "OnInvocationFailed:Increment" }, log);
    }

    /// <summary>
    /// Verifies that a failure to create the subject is not cached, so the next invocation creates the subject again.
    /// </summary>
    [Fact]
    public void Invoke_RetriesCreation_AfterCreateSubjectFailed()
    {
        var proxy = new CounterProxy((_, call) => call == 1
            ? throw new IOException("The disk is unavailable.")
            : new Counter(call));

        Assert.Throws<IOException>(() => proxy.Increment());
        var count = proxy.Increment();

        Assert.Equal(1, count);
        Assert.Equal(2, proxy.Id);
        Assert.True(proxy.IsSubjectCreated);
        Assert.Equal(2, proxy.CreateCalls);
    }

    /// <summary>
    /// Verifies that an <see cref="InvalidOperationException"/> is thrown and reported to <c>OnInvocationFailed</c>
    /// when <c>CreateSubject</c> returns <see langword="null"/>, and that the subject stays not created.
    /// </summary>
    [Fact]
    public void Invoke_ThrowsInvalidOperationException_WhenCreateSubjectReturnsNull()
    {
        var log = new List<string>();
        var proxy = new CounterProxy((_, _) => null, log);

        var exception = Assert.Throws<InvalidOperationException>(() => proxy.Increment());

        Assert.Equal(
            $"The factory method {typeof(CounterProxy).FullName}.CreateSubject returned null.",
            exception.Message);
        Assert.Same(exception, proxy.ObservedFailure);
        Assert.False(proxy.IsSubjectCreated);
        Assert.Equal(new[] { "OnInvoking:Increment", "CreateSubject", "OnInvocationFailed:Increment" }, log);
    }

    /// <summary>
    /// Verifies that invoking an operation of the proxy from <c>CreateSubject</c> throws an
    /// <see cref="InvalidOperationException"/> instead of recursing, and that the proxy recovers afterward.
    /// </summary>
    [Fact]
    public void Invoke_ThrowsInvalidOperationException_WhenCreateSubjectInvokesProxy()
    {
        var log = new List<string>();
        var proxy = new CounterProxy((self, call) => call == 1 ? new Counter(self.Id) : new Counter(call), log);

        var exception = Assert.Throws<InvalidOperationException>(() => proxy.Increment());

        Assert.Equal(
            $"The factory method {typeof(CounterProxy).FullName}.CreateSubject invoked an operation of the proxy " +
            "whose subject it is creating.",
            exception.Message);
        Assert.False(proxy.IsSubjectCreated);
        Assert.Equal(
            new[]
            {
                "OnInvoking:Increment", "CreateSubject", "OnInvoking:Id", "OnInvocationFailed:Id",
                "OnInvocationFailed:Increment"
            },
            log);

        Assert.Equal(1, proxy.Increment());
        Assert.Equal(2, proxy.Id);
    }

    /// <summary>
    /// Verifies that the subject is created exactly once when the first operations are invoked from multiple threads at
    /// the same time, and that every thread uses the same subject.
    /// </summary>
    [Fact]
    public void Invoke_CreatesSubjectOnce_WhenFirstUsedConcurrently()
    {
        var proxy = new CounterProxy((_, call) =>
        {
            // Keep creation slow so that the other threads arrive while it is in progress.
            Thread.Sleep(50);
            return new Counter(call);
        });
        var subjectIds = new int[ConcurrentThreadCount];

        RunConcurrently(index =>
        {
            proxy.Increment();
            subjectIds[index] = proxy.Id;
        });

        Assert.Equal(1, proxy.CreateCalls);
        Assert.All(subjectIds, id => Assert.Equal(1, id));
        Assert.Equal(ConcurrentThreadCount + 1, proxy.Increment());
    }

    /// <summary>
    /// Verifies that the proxy can be used through the subject interface, like the real subject.
    /// </summary>
    [Fact]
    public void Proxy_StandsInForSubject_InClientCode()
    {
        ICounter direct = new Counter(1);
        ICounter proxied = new CounterProxy();

        Assert.Equal(CountTwice(direct), CountTwice(proxied));
    }

    private static int CountTwice(ICounter counter)
    {
        counter.Increment();
        return counter.Increment();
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

    private interface ICounter
    {
        string Name { get; }

        int Id { get; }

        int Increment();
    }

    private sealed class Counter : ICounter
    {
        private readonly List<string>? _log;
        private int _count;

        public Counter(int id, List<string>? log = null)
        {
            Id = id;
            _log = log;
        }

        public string Name
        {
            get { return CounterProxy.CounterName; }
        }

        public int Id { get; }

        public int Increment()
        {
            _log?.Add("Counter.Increment");
            return Interlocked.Increment(ref _count);
        }
    }

    private sealed class CounterProxy : VirtualProxy<ICounter>, ICounter
    {
        public const string CounterName = "counter";

        private readonly Func<CounterProxy, int, ICounter?> _factory;
        private readonly List<string>? _log;
        private int _createCalls;

        public CounterProxy(Func<CounterProxy, int, ICounter?>? factory = null, List<string>? log = null)
        {
            _factory = factory ?? ((_, call) => new Counter(call, log));
            _log = log;
        }

        public string? DeniedOperation { get; init; }

        public Exception? ObservedFailure { get; private set; }

        public int CreateCalls
        {
            get { return Volatile.Read(ref _createCalls); }
        }

        public string Name
        {
            get { return CounterName; }
        }

        public int Id
        {
            get { return Invoke(counter => counter.Id); }
        }

        public int Increment()
        {
            return Invoke(counter => counter.Increment());
        }

        protected override ICounter CreateSubject()
        {
            var call = Interlocked.Increment(ref _createCalls);
            _log?.Add("CreateSubject");

            // Returns null when the factory does, so that the tests can check how the proxy handles it.
            return _factory(this, call)!;
        }

        protected override void OnInvoking(string operationName)
        {
            _log?.Add($"OnInvoking:{operationName}");
            if (operationName == DeniedOperation)
            {
                throw new UnauthorizedAccessException($"{operationName} is denied.");
            }
        }

        protected override void OnInvoked(string operationName)
        {
            _log?.Add($"OnInvoked:{operationName}");
        }

        protected override void OnInvocationFailed(string operationName, Exception exception)
        {
            _log?.Add($"OnInvocationFailed:{operationName}");
            ObservedFailure = exception;
        }
    }
}
