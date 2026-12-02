using DesignPatterns.Creational;

namespace DesignPatterns.Tests.Creational;

/// <summary>
/// Tests for <see cref="ThreadSafeSingleton{T}"/>.
/// </summary>
/// <remarks>
/// Singleton state is static per closed generic type, so every test uses its own dedicated singleton type to remain
/// independent of test execution order.
/// </remarks>
public class ThreadSafeSingletonTests
{
    private const int ConcurrentThreadCount = 16;

    /// <summary>
    /// Verifies that the instance is created lazily on first access rather than eagerly.
    /// </summary>
    [Fact]
    public void Instance_IsCreatedLazily_OnFirstAccess()
    {
        Assert.False(LazySingleton.IsInstanceCreated);
        Assert.Equal(0, LazySingleton.ConstructorCalls);

        _ = LazySingleton.Instance;

        Assert.True(LazySingleton.IsInstanceCreated);
        Assert.Equal(1, LazySingleton.ConstructorCalls);
    }

    /// <summary>
    /// Verifies that repeated accesses return the same instance without constructing it again.
    /// </summary>
    [Fact]
    public void Instance_ReturnsSameInstance_OnRepeatedAccess()
    {
        var first = RepeatedAccessSingleton.Instance;
        var second = RepeatedAccessSingleton.Instance;

        Assert.NotNull(first);
        Assert.Same(first, second);
        Assert.Equal(1, RepeatedAccessSingleton.ConstructorCalls);
    }

    /// <summary>
    /// Verifies that <c>OnCreate</c> is invoked exactly once, after construction, regardless of how many times the
    /// instance is accessed.
    /// </summary>
    [Fact]
    public void OnCreate_IsInvokedOnceAfterConstruction()
    {
        for (var i = 0; i < 3; i++)
        {
            _ = OnCreateSingleton.Instance;
        }

        Assert.Equal(1, OnCreateSingleton.OnCreateCalls);
        Assert.True(OnCreateSingleton.Instance.WasConstructedBeforeOnCreate);
    }

    /// <summary>
    /// Verifies that concurrent first accesses from multiple threads create exactly one instance and that every thread
    /// observes the fully initialized instance.
    /// </summary>
    [Fact]
    public void Instance_CreatesSingleInstance_WhenAccessedConcurrently()
    {
        var instances = new ConcurrentSingleton[ConcurrentThreadCount];
        var observedInitialized = new bool[ConcurrentThreadCount];
        using var startSignal = new Barrier(ConcurrentThreadCount);

        var threads = Enumerable.Range(0, ConcurrentThreadCount)
            .Select(index => new Thread(() =>
            {
                startSignal.SignalAndWait();
                var instance = ConcurrentSingleton.Instance;
                instances[index] = instance;
                observedInitialized[index] = instance.IsInitialized;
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

        Assert.Equal(1, ConcurrentSingleton.ConstructorCalls);
        Assert.Equal(1, ConcurrentSingleton.OnCreateCalls);
        Assert.All(instances, instance => Assert.Same(instances[0], instance));
        Assert.All(observedInitialized, Assert.True);
    }

    /// <summary>
    /// Verifies that each derived type maintains its own independent singleton instance.
    /// </summary>
    [Fact]
    public void Instance_IsIndependent_PerDerivedType()
    {
        var first = FirstIndependentSingleton.Instance;
        var second = SecondIndependentSingleton.Instance;

        Assert.IsType<FirstIndependentSingleton>(first);
        Assert.IsType<SecondIndependentSingleton>(second);
        Assert.NotSame(first, second);
    }

    /// <summary>
    /// Verifies that accessing <c>Instance</c> from within <c>OnCreate</c> is detected instead of recursing forever.
    /// </summary>
    [Fact]
    public void Instance_Throws_WhenAccessedRecursivelyDuringCreation()
    {
        Assert.Throws<InvalidOperationException>(() => RecursiveSingleton.Instance);
        Assert.False(RecursiveSingleton.IsInstanceCreated);
    }

    /// <summary>
    /// Verifies that a failure during creation is cached and rethrown on subsequent accesses without constructing the
    /// instance again.
    /// </summary>
    [Fact]
    public void Instance_RethrowsCachedException_WhenCreationFails()
    {
        var first = Assert.Throws<InvalidOperationException>(() => FailingSingleton.Instance);
        var second = Assert.Throws<InvalidOperationException>(() => FailingSingleton.Instance);

        Assert.Equal(FailingSingleton.FailureMessage, first.Message);
        Assert.Equal(FailingSingleton.FailureMessage, second.Message);
        Assert.Equal(1, FailingSingleton.ConstructorCalls);
        Assert.False(FailingSingleton.IsInstanceCreated);
    }

    private sealed class LazySingleton : ThreadSafeSingleton<LazySingleton>
    {
        private static int _constructorCalls;

        public LazySingleton()
        {
            Interlocked.Increment(ref _constructorCalls);
        }

        public static int ConstructorCalls
        {
            get { return Volatile.Read(ref _constructorCalls); }
        }
    }

    private sealed class RepeatedAccessSingleton : ThreadSafeSingleton<RepeatedAccessSingleton>
    {
        private static int _constructorCalls;

        public RepeatedAccessSingleton()
        {
            Interlocked.Increment(ref _constructorCalls);
        }

        public static int ConstructorCalls
        {
            get { return Volatile.Read(ref _constructorCalls); }
        }
    }

    private sealed class OnCreateSingleton : ThreadSafeSingleton<OnCreateSingleton>
    {
        private static int _onCreateCalls;
        private readonly bool _constructed;

        public OnCreateSingleton()
        {
            _constructed = true;
        }

        public static int OnCreateCalls
        {
            get { return Volatile.Read(ref _onCreateCalls); }
        }

        public bool WasConstructedBeforeOnCreate { get; private set; }

        protected override void OnCreate()
        {
            Interlocked.Increment(ref _onCreateCalls);
            WasConstructedBeforeOnCreate = _constructed;
        }
    }

    private sealed class ConcurrentSingleton : ThreadSafeSingleton<ConcurrentSingleton>
    {
        private static int _constructorCalls;
        private static int _onCreateCalls;

        public ConcurrentSingleton()
        {
            Interlocked.Increment(ref _constructorCalls);

            // Widen the race window so that concurrent first accesses overlap with construction.
            Thread.Sleep(50);
        }

        public static int ConstructorCalls
        {
            get { return Volatile.Read(ref _constructorCalls); }
        }

        public static int OnCreateCalls
        {
            get { return Volatile.Read(ref _onCreateCalls); }
        }

        public bool IsInitialized { get; private set; }

        protected override void OnCreate()
        {
            Interlocked.Increment(ref _onCreateCalls);
            Thread.Sleep(50);
            IsInitialized = true;
        }
    }

    private sealed class FirstIndependentSingleton : ThreadSafeSingleton<FirstIndependentSingleton>
    {
    }

    private sealed class SecondIndependentSingleton : ThreadSafeSingleton<SecondIndependentSingleton>
    {
    }

    private sealed class RecursiveSingleton : ThreadSafeSingleton<RecursiveSingleton>
    {
        protected override void OnCreate()
        {
            _ = Instance;
        }
    }

    private sealed class FailingSingleton : ThreadSafeSingleton<FailingSingleton>
    {
        public const string FailureMessage = "Initialization failed.";

        private static int _constructorCalls;

        public FailingSingleton()
        {
            Interlocked.Increment(ref _constructorCalls);
        }

        public static int ConstructorCalls
        {
            get { return Volatile.Read(ref _constructorCalls); }
        }

        protected override void OnCreate()
        {
            throw new InvalidOperationException(FailureMessage);
        }
    }
}
