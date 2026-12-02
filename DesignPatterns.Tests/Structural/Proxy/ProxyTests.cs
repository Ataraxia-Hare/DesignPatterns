using System.Runtime.CompilerServices;
using DesignPatterns.Structural;

namespace DesignPatterns.Tests.Structural;

/// <summary>
/// Tests for <see cref="Proxy{TSubject}"/>.
/// </summary>
/// <remarks>
/// Every test creates its own subject and proxy, so the tests are independent of each other and of the test execution
/// order.
/// </remarks>
public class ProxyTests
{
    private const int ConcurrentThreadCount = 16;

    /// <summary>
    /// Verifies that an operation with a result is forwarded to the subject and that its result is returned unchanged.
    /// </summary>
    [Fact]
    public void Invoke_ForwardsOperation_AndReturnsResultOfSubject()
    {
        var account = new Account(100m);
        var proxy = new RecordingProxy(account);

        var balance = proxy.Withdraw(30m);

        Assert.Equal(70m, balance);
        Assert.Equal(70m, account.Balance);
    }

    /// <summary>
    /// Verifies that an operation without a result is forwarded to the subject.
    /// </summary>
    [Fact]
    public void Invoke_ForwardsOperationWithoutResult_ToSubject()
    {
        var account = new Account(100m);
        var proxy = new RecordingProxy(account);

        proxy.Deposit(25m);

        Assert.Equal(125m, account.Balance);
    }

    /// <summary>
    /// Verifies that client code written against the subject interface behaves the same with the proxy as with the
    /// real subject.
    /// </summary>
    [Fact]
    public void Proxy_StandsInForSubject_InClientCode()
    {
        IAccount direct = new Account(100m);
        IAccount proxied = new RecordingProxy(new Account(100m));

        Assert.Equal(PayBill(direct), PayBill(proxied));
    }

    /// <summary>
    /// Verifies that <c>OnInvoking</c> runs before the subject is reached and <c>OnInvoked</c> after it returned.
    /// </summary>
    [Fact]
    public void Invoke_RunsHooksAroundOperation_InOrder()
    {
        var log = new List<string>();
        var proxy = new RecordingProxy(new Account(100m, log), log);

        proxy.Deposit(25m);

        Assert.Equal(new[] { "OnInvoking:Deposit", "Account.Deposit", "OnInvoked:Deposit" }, log);
    }

    /// <summary>
    /// Verifies that the hooks identify each operation by the name of the member that forwarded it, for methods and
    /// properties alike.
    /// </summary>
    [Fact]
    public void Invoke_IdentifiesOperation_ByNameOfCallingMember()
    {
        var log = new List<string>();
        var proxy = new RecordingProxy(new Account(100m), log);

        proxy.Deposit(10m);
        _ = proxy.Withdraw(5m);
        _ = proxy.Balance;

        Assert.Equal(
            new[]
            {
                "OnInvoking:Deposit", "OnInvoked:Deposit",
                "OnInvoking:Withdraw", "OnInvoked:Withdraw",
                "OnInvoking:Balance", "OnInvoked:Balance"
            },
            log);
    }

    /// <summary>
    /// Verifies that an explicitly specified operation name is passed to the hooks instead of the calling member name.
    /// </summary>
    [Fact]
    public void Invoke_UsesExplicitOperationName_WhenSpecified()
    {
        var log = new List<string>();
        var proxy = new RecordingProxy(new Account(100m), log);

        var balance = proxy.InvokeAs(account => account.Balance, "ReadBalance");
        proxy.InvokeAs(account => account.Deposit(1m), "Topup");

        Assert.Equal(100m, balance);
        Assert.Equal(
            new[] { "OnInvoking:ReadBalance", "OnInvoked:ReadBalance", "OnInvoking:Topup", "OnInvoked:Topup" },
            log);
    }

    /// <summary>
    /// Verifies that throwing from <c>OnInvoking</c> denies the operation: the exception reaches the caller, the
    /// subject is not reached and no other hook runs.
    /// </summary>
    [Fact]
    public void Invoke_DoesNotReachSubject_WhenOnInvokingThrows()
    {
        var log = new List<string>();
        var account = new Account(100m, log);
        var proxy = new RecordingProxy(account, log) { DeniedOperation = nameof(IAccount.Withdraw) };

        var exception = Assert.Throws<UnauthorizedAccessException>(() => proxy.Withdraw(30m));

        Assert.Equal("Withdraw is denied.", exception.Message);
        Assert.Equal(100m, account.Balance);
        Assert.Equal(new[] { "OnInvoking:Withdraw" }, log);
    }

    /// <summary>
    /// Verifies that a denied operation does not prevent other operations from being forwarded.
    /// </summary>
    [Fact]
    public void Invoke_ForwardsOtherOperations_WhenOneOperationIsDenied()
    {
        var account = new Account(100m);
        var proxy = new RecordingProxy(account) { DeniedOperation = nameof(IAccount.Withdraw) };

        Assert.Throws<UnauthorizedAccessException>(() => proxy.Withdraw(30m));
        proxy.Deposit(5m);

        Assert.Equal(105m, proxy.Balance);
    }

    /// <summary>
    /// Verifies that a failure of the subject is reported to <c>OnInvocationFailed</c> and that the original exception
    /// is rethrown to the caller without calling <c>OnInvoked</c>.
    /// </summary>
    [Fact]
    public void Invoke_CallsOnInvocationFailed_AndRethrowsOriginalException_WhenOperationThrows()
    {
        var log = new List<string>();
        var account = new Account(10m, log);
        var proxy = new RecordingProxy(account, log);

        var exception = Assert.Throws<InvalidOperationException>(() => proxy.Withdraw(30m));

        Assert.Equal(Account.InsufficientFundsMessage, exception.Message);
        Assert.Same(exception, proxy.ObservedFailure);
        Assert.Equal(10m, account.Balance);
        Assert.Equal(new[] { "OnInvoking:Withdraw", "Account.Withdraw", "OnInvocationFailed:Withdraw" }, log);
    }

    /// <summary>
    /// Verifies that the exception rethrown after <c>OnInvocationFailed</c> keeps the stack trace of the subject.
    /// </summary>
    [Fact]
    public void Invoke_PreservesStackTrace_WhenRethrowingFailure()
    {
        var proxy = new RecordingProxy(new Account(0m));

        var exception = Assert.Throws<InvalidOperationException>(() => proxy.Withdraw(1m));

        Assert.Contains($"{nameof(Account)}.{nameof(Account.Withdraw)}", exception.StackTrace);
    }

    /// <summary>
    /// Verifies that an exception thrown by <c>OnInvocationFailed</c> replaces the failure of the subject.
    /// </summary>
    [Fact]
    public void Invoke_PropagatesHookException_WhenOnInvocationFailedThrows()
    {
        var proxy = new RecordingProxy(new Account(0m)) { ThrowFromOnInvocationFailed = true };

        var exception = Assert.Throws<InvalidOperationException>(() => proxy.Withdraw(1m));

        Assert.Equal(RecordingProxy.OnInvocationFailedMessage, exception.Message);
        Assert.IsType<InvalidOperationException>(proxy.ObservedFailure);
        Assert.Equal(Account.InsufficientFundsMessage, proxy.ObservedFailure!.Message);
    }

    /// <summary>
    /// Verifies that an exception thrown by <c>OnInvoked</c> reaches the caller after the operation has taken effect and
    /// is not reported as a failure of the subject.
    /// </summary>
    [Fact]
    public void Invoke_PropagatesHookException_WithoutCallingOnInvocationFailed_WhenOnInvokedThrows()
    {
        var log = new List<string>();
        var account = new Account(100m);
        var proxy = new RecordingProxy(account, log) { ThrowFromOnInvoked = true };

        var exception = Assert.Throws<InvalidOperationException>(() => proxy.Deposit(25m));

        Assert.Equal(RecordingProxy.OnInvokedMessage, exception.Message);
        Assert.Equal(125m, account.Balance);
        Assert.Null(proxy.ObservedFailure);
        Assert.Equal(new[] { "OnInvoking:Deposit", "OnInvoked:Deposit" }, log);
    }

    /// <summary>
    /// Verifies that a proxy that does not override any hook simply forwards every operation.
    /// </summary>
    [Fact]
    public void Invoke_ForwardsOperations_WhenNoHookIsOverridden()
    {
        var account = new Account(100m);
        var proxy = new ForwardingProxy(account);

        proxy.Deposit(20m);
        var balance = proxy.Withdraw(50m);

        Assert.Equal(70m, balance);
        Assert.Equal(70m, proxy.Balance);
    }

    /// <summary>
    /// Verifies that a null subject is rejected.
    /// </summary>
    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenSubjectIsNull()
    {
        Assert.Throws<ArgumentNullException>("subject", () => new ForwardingProxy(null!));
    }

    /// <summary>
    /// Verifies that a null operation is rejected by both overloads before any hook runs.
    /// </summary>
    [Fact]
    public void Invoke_ThrowsArgumentNullException_WhenOperationIsNull()
    {
        var log = new List<string>();
        var proxy = new RecordingProxy(new Account(100m), log);

        Assert.Throws<ArgumentNullException>("operation", () => proxy.InvokeAs((Func<IAccount, decimal>)null!, "Read"));
        Assert.Throws<ArgumentNullException>("operation", () => proxy.InvokeAs((Action<IAccount>)null!, "Write"));
        Assert.Empty(log);
    }

    /// <summary>
    /// Verifies that a null operation name is rejected by both overloads before any hook runs.
    /// </summary>
    [Fact]
    public void Invoke_ThrowsArgumentNullException_WhenOperationNameIsNull()
    {
        var log = new List<string>();
        var account = new Account(100m);
        var proxy = new RecordingProxy(account, log);

        Assert.Throws<ArgumentNullException>("operationName", () => proxy.InvokeAs(a => a.Balance, null!));
        Assert.Throws<ArgumentNullException>("operationName", () => proxy.InvokeAs(a => a.Deposit(1m), null!));
        Assert.Equal(100m, account.Balance);
        Assert.Empty(log);
    }

    /// <summary>
    /// Verifies that operations can be invoked from multiple threads at the same time and that the hooks run for every
    /// one of them.
    /// </summary>
    [Fact]
    public void Invoke_ForwardsEveryOperation_WhenCalledConcurrently()
    {
        const int depositsPerThread = 100;
        var account = new Account(0m);
        var proxy = new CountingProxy(account);

        RunConcurrently(_ =>
        {
            for (var i = 0; i < depositsPerThread; i++)
            {
                proxy.Deposit(1m);
            }
        });

        Assert.Equal(ConcurrentThreadCount * depositsPerThread, account.Balance);
        Assert.Equal(ConcurrentThreadCount * depositsPerThread, proxy.InvokingCalls);
        Assert.Equal(ConcurrentThreadCount * depositsPerThread, proxy.InvokedCalls);
    }

    private static decimal PayBill(IAccount account)
    {
        account.Deposit(50m);
        account.Withdraw(30m);
        return account.Balance;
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

    private interface IAccount
    {
        decimal Balance { get; }

        void Deposit(decimal amount);

        decimal Withdraw(decimal amount);
    }

    private sealed class Account : IAccount
    {
        public const string InsufficientFundsMessage = "Insufficient funds.";

        private readonly object _lock = new object();
        private readonly List<string>? _log;
        private decimal _balance;

        public Account(decimal balance, List<string>? log = null)
        {
            _balance = balance;
            _log = log;
        }

        public decimal Balance
        {
            get
            {
                lock (_lock)
                {
                    return _balance;
                }
            }
        }

        public void Deposit(decimal amount)
        {
            _log?.Add("Account.Deposit");
            lock (_lock)
            {
                _balance += amount;
            }
        }

        // Keep this frame in stack traces so that the tests can check that the original stack trace is preserved.
        [MethodImpl(MethodImplOptions.NoInlining)]
        public decimal Withdraw(decimal amount)
        {
            _log?.Add("Account.Withdraw");
            lock (_lock)
            {
                if (amount > _balance)
                {
                    throw new InvalidOperationException(InsufficientFundsMessage);
                }

                _balance -= amount;
                return _balance;
            }
        }
    }

    private sealed class ForwardingProxy : Proxy<IAccount>, IAccount
    {
        public ForwardingProxy(IAccount account) : base(account)
        {
        }

        public decimal Balance
        {
            get { return Invoke(account => account.Balance); }
        }

        public void Deposit(decimal amount)
        {
            Invoke(account => account.Deposit(amount));
        }

        public decimal Withdraw(decimal amount)
        {
            return Invoke(account => account.Withdraw(amount));
        }
    }

    private sealed class RecordingProxy : Proxy<IAccount>, IAccount
    {
        public const string OnInvokedMessage = "OnInvoked failed.";
        public const string OnInvocationFailedMessage = "OnInvocationFailed failed.";

        private readonly List<string> _log;

        public RecordingProxy(IAccount account, List<string>? log = null) : base(account)
        {
            _log = log ?? new List<string>();
        }

        public string? DeniedOperation { get; init; }

        public bool ThrowFromOnInvoked { get; init; }

        public bool ThrowFromOnInvocationFailed { get; init; }

        public Exception? ObservedFailure { get; private set; }

        public decimal Balance
        {
            get { return Invoke(account => account.Balance); }
        }

        public void Deposit(decimal amount)
        {
            Invoke(account => account.Deposit(amount));
        }

        public decimal Withdraw(decimal amount)
        {
            return Invoke(account => account.Withdraw(amount));
        }

        public TResult InvokeAs<TResult>(Func<IAccount, TResult> operation, string operationName)
        {
            return Invoke(operation, operationName);
        }

        public void InvokeAs(Action<IAccount> operation, string operationName)
        {
            Invoke(operation, operationName);
        }

        protected override void OnInvoking(string operationName)
        {
            _log.Add($"OnInvoking:{operationName}");
            if (operationName == DeniedOperation)
            {
                throw new UnauthorizedAccessException($"{operationName} is denied.");
            }
        }

        protected override void OnInvoked(string operationName)
        {
            _log.Add($"OnInvoked:{operationName}");
            if (ThrowFromOnInvoked)
            {
                throw new InvalidOperationException(OnInvokedMessage);
            }
        }

        protected override void OnInvocationFailed(string operationName, Exception exception)
        {
            _log.Add($"OnInvocationFailed:{operationName}");
            ObservedFailure = exception;
            if (ThrowFromOnInvocationFailed)
            {
                throw new InvalidOperationException(OnInvocationFailedMessage);
            }
        }
    }

    private sealed class CountingProxy : Proxy<IAccount>, IAccount
    {
        private int _invokedCalls;
        private int _invokingCalls;

        public CountingProxy(IAccount account) : base(account)
        {
        }

        public int InvokingCalls
        {
            get { return Volatile.Read(ref _invokingCalls); }
        }

        public int InvokedCalls
        {
            get { return Volatile.Read(ref _invokedCalls); }
        }

        public decimal Balance
        {
            get { return Invoke(account => account.Balance); }
        }

        public void Deposit(decimal amount)
        {
            Invoke(account => account.Deposit(amount));
        }

        public decimal Withdraw(decimal amount)
        {
            return Invoke(account => account.Withdraw(amount));
        }

        protected override void OnInvoking(string operationName)
        {
            Interlocked.Increment(ref _invokingCalls);
        }

        protected override void OnInvoked(string operationName)
        {
            Interlocked.Increment(ref _invokedCalls);
        }
    }
}
