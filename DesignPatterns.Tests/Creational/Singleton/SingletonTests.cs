using DesignPatterns.Creational;

namespace DesignPatterns.Tests.Creational;

/// <summary>
/// Tests for <see cref="Singleton{T}"/>.
/// </summary>
/// <remarks>
/// Singleton state is static per closed generic type, so every test uses its own dedicated singleton type to remain
/// independent of test execution order. <see cref="Singleton{T}"/> makes no thread-safety guarantees, so no concurrent
/// scenarios are covered here.
/// </remarks>
public class SingletonTests
{
    /// <summary>
    /// Verifies that the instance is created lazily on first access rather than eagerly.
    /// </summary>
    [Fact]
    public void Instance_IsCreatedLazily_OnFirstAccess()
    {
        Assert.Equal(0, LazySingleton.ConstructorCalls);

        _ = LazySingleton.Instance;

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
        Assert.Same(first, FirstIndependentSingleton.Instance);
        Assert.Same(second, SecondIndependentSingleton.Instance);
    }

    /// <summary>
    /// Verifies that <c>OnCreate</c> runs after construction and before the instance is returned to the caller.
    /// </summary>
    [Fact]
    public void OnCreate_InitializesInstance_BeforeItIsReturned()
    {
        var instance = InitializedSingleton.Instance;

        Assert.True(instance.WasConstructedBeforeOnCreate);
        Assert.True(instance.IsInitialized);
    }

    /// <summary>
    /// Verifies that <c>OnCreate</c> is invoked exactly once, regardless of how many times the instance is accessed.
    /// </summary>
    [Fact]
    public void OnCreate_IsInvokedOnce_OnRepeatedAccess()
    {
        for (var i = 0; i < 3; i++)
        {
            _ = OnCreateCountingSingleton.Instance;
        }

        Assert.Equal(1, OnCreateCountingSingleton.OnCreateCalls);
    }

    /// <summary>
    /// Verifies that a failure in <c>OnCreate</c> does not leave a partially initialized instance behind: the failure
    /// surfaces to the caller and creation is attempted again on the next access.
    /// </summary>
    [Fact]
    public void Instance_RetriesCreation_WhenOnCreateFails()
    {
        Assert.Throws<InvalidOperationException>(() => FlakySingleton.Instance);

        var instance = FlakySingleton.Instance;

        Assert.True(instance.IsInitialized);
        Assert.Same(instance, FlakySingleton.Instance);
        Assert.Equal(2, FlakySingleton.OnCreateCalls);
    }

    private sealed class LazySingleton : Singleton<LazySingleton>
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

    private sealed class RepeatedAccessSingleton : Singleton<RepeatedAccessSingleton>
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

    private sealed class FirstIndependentSingleton : Singleton<FirstIndependentSingleton>
    {
    }

    private sealed class SecondIndependentSingleton : Singleton<SecondIndependentSingleton>
    {
    }

    private sealed class InitializedSingleton : Singleton<InitializedSingleton>
    {
        private readonly bool _constructed;

        public InitializedSingleton()
        {
            _constructed = true;
        }

        public bool WasConstructedBeforeOnCreate { get; private set; }

        public bool IsInitialized { get; private set; }

        protected override void OnCreate()
        {
            WasConstructedBeforeOnCreate = _constructed;
            IsInitialized = true;
        }
    }

    private sealed class OnCreateCountingSingleton : Singleton<OnCreateCountingSingleton>
    {
        private static int _onCreateCalls;

        public static int OnCreateCalls
        {
            get { return Volatile.Read(ref _onCreateCalls); }
        }

        protected override void OnCreate()
        {
            Interlocked.Increment(ref _onCreateCalls);
        }
    }

    private sealed class FlakySingleton : Singleton<FlakySingleton>
    {
        private static int _onCreateCalls;

        public static int OnCreateCalls
        {
            get { return Volatile.Read(ref _onCreateCalls); }
        }

        public bool IsInitialized { get; private set; }

        protected override void OnCreate()
        {
            // Only the first initialization attempt fails.
            if (Interlocked.Increment(ref _onCreateCalls) == 1)
            {
                throw new InvalidOperationException("Initialization failed.");
            }

            IsInitialized = true;
        }
    }
}
