using System.Collections.Concurrent;
using DesignPatterns.Creational;

namespace DesignPatterns.Tests.Creational;

/// <summary>
/// Tests for <see cref="AbstractFactoryRegistry{TKey, TFactory}"/>.
/// </summary>
/// <remarks>
/// Every test builds its own registry, so the tests are independent of each other and of the execution order.
/// </remarks>
public class AbstractFactoryRegistryTests
{
    private const int ConcurrentThreadCount = 16;

    /// <summary>
    /// Verifies that a factory that was registered as an instance is returned as is.
    /// </summary>
    [Fact]
    public void Get_ReturnsRegisteredInstance()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();
        var factory = new NamedFactory("sql");
        registry.Register("sql", factory);

        Assert.Same(factory, registry.Get("sql"));
        Assert.Same(factory, registry.Get("sql"));
    }

    /// <summary>
    /// Verifies that a factory that was registered as a creator is built by that creator.
    /// </summary>
    [Fact]
    public void Get_ReturnsFactoryBuiltByCreator()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();
        registry.Register("sql", () => new NamedFactory("sql"));

        var factory = registry.Get("sql");

        Assert.IsType<NamedFactory>(factory);
        Assert.Equal("sql", factory.Name);
    }

    /// <summary>
    /// Verifies that requesting a key without a registration fails and names the key.
    /// </summary>
    [Fact]
    public void Get_Throws_WhenKeyIsNotRegistered()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();

        var exception = Assert.Throws<KeyNotFoundException>(() => registry.Get("missing"));

        Assert.Contains("missing", exception.Message);
    }

    /// <summary>
    /// Verifies that <see cref="AbstractFactoryRegistry{TKey, TFactory}.GetOrDefault"/> returns registered factories.
    /// </summary>
    [Fact]
    public void GetOrDefault_ReturnsFactory_WhenKeyIsRegistered()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();
        var factory = new NamedFactory("sql");
        registry.Register("sql", factory);

        Assert.Same(factory, registry.GetOrDefault("sql"));
    }

    /// <summary>
    /// Verifies that <see cref="AbstractFactoryRegistry{TKey, TFactory}.GetOrDefault"/> returns <see langword="null"/>
    /// instead of throwing when no factory is registered.
    /// </summary>
    [Fact]
    public void GetOrDefault_ReturnsNull_WhenKeyIsNotRegistered()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();

        Assert.Null(registry.GetOrDefault("missing"));
    }

    /// <summary>
    /// Verifies that a creator is not invoked during registration or by key lookups, runs on the first request and
    /// never runs again afterwards.
    /// </summary>
    [Fact]
    public void Get_CreatesFactoryLazilyAndOnlyOnce()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();
        var creatorCalls = 0;
        registry.Register("lazy", () =>
        {
            creatorCalls++;
            return new NamedFactory("lazy");
        });

        Assert.True(registry.IsRegistered("lazy"));
        Assert.Equal(new[] { "lazy" }, registry.Keys);
        Assert.Equal(0, creatorCalls);

        var first = registry.Get("lazy");
        var second = registry.Get("lazy");

        Assert.Same(first, second);
        Assert.Equal(1, creatorCalls);
    }

    /// <summary>
    /// Verifies that a creator that returns <see langword="null"/> is reported instead of leaking a null factory.
    /// </summary>
    [Fact]
    public void Get_Throws_WhenCreatorReturnsNull()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();
        registry.Register("null-creator", () => null!);

        var exception = Assert.Throws<InvalidOperationException>(() => registry.Get("null-creator"));

        Assert.Contains("null-creator", exception.Message);
    }

    /// <summary>
    /// Verifies that a failure of a creator is cached and rethrown on later requests without invoking the creator
    /// again.
    /// </summary>
    [Fact]
    public void Get_RethrowsCachedException_WhenCreatorFails()
    {
        const string failureMessage = "Factory creation failed.";
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();
        var creatorCalls = 0;
        registry.Register("failing", () =>
        {
            creatorCalls++;
            throw new NotSupportedException(failureMessage);
        });

        var first = Assert.Throws<NotSupportedException>(() => registry.Get("failing"));
        var second = Assert.Throws<NotSupportedException>(() => registry.Get("failing"));

        Assert.Equal(failureMessage, first.Message);
        Assert.Equal(failureMessage, second.Message);
        Assert.Equal(1, creatorCalls);
    }

    /// <summary>
    /// Verifies that a creator that requests its own key is detected instead of recursing forever.
    /// </summary>
    [Fact]
    public void Get_Throws_WhenCreatorRequestsItsOwnKey()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();
        registry.Register("recursive", () => registry.Get("recursive"));

        Assert.Throws<InvalidOperationException>(() => registry.Get("recursive"));
    }

    /// <summary>
    /// Verifies that concurrent first requests create the factory exactly once and that every thread receives that
    /// same factory.
    /// </summary>
    [Fact]
    public void Get_InvokesCreatorOnce_WhenRequestedConcurrently()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();
        var creatorCalls = 0;
        registry.Register("shared", () =>
        {
            Interlocked.Increment(ref creatorCalls);

            // Widen the race window so that concurrent first requests overlap with the creation.
            Thread.Sleep(50);
            return new NamedFactory("shared");
        });
        var factories = new INamedFactory[ConcurrentThreadCount];

        RunConcurrently(index => factories[index] = registry.Get("shared"));

        Assert.Equal(1, Volatile.Read(ref creatorCalls));
        Assert.All(factories, factory => Assert.Same(factories[0], factory));
    }

    /// <summary>
    /// Verifies that registering a key twice is rejected for instances and keeps the original registration.
    /// </summary>
    [Fact]
    public void Register_Throws_WhenKeyIsAlreadyRegistered_ForInstances()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();
        var original = new NamedFactory("original");
        registry.Register("sql", original);

        var exception = Assert.Throws<ArgumentException>(() => registry.Register("sql", new NamedFactory("duplicate")));

        Assert.Equal("key", exception.ParamName);
        Assert.Contains("sql", exception.Message);
        Assert.Same(original, registry.Get("sql"));
    }

    /// <summary>
    /// Verifies that registering a key twice is rejected for creators, keeps the original registration and never
    /// invokes the rejected creator.
    /// </summary>
    [Fact]
    public void Register_Throws_WhenKeyIsAlreadyRegistered_ForCreators()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();
        var rejectedCreatorCalls = 0;
        registry.Register("sql", () => new NamedFactory("original"));

        var exception = Assert.Throws<ArgumentException>(() => registry.Register("sql", () =>
        {
            rejectedCreatorCalls++;
            return new NamedFactory("duplicate");
        }));

        Assert.Equal("key", exception.ParamName);
        Assert.Equal("original", registry.Get("sql").Name);
        Assert.Equal(0, rejectedCreatorCalls);
    }

    /// <summary>
    /// Verifies that registering a <see langword="null"/> factory is rejected.
    /// </summary>
    [Fact]
    public void Register_Throws_WhenFactoryIsNull()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();

        var exception = Assert.Throws<ArgumentNullException>(() => registry.Register("sql", (INamedFactory)null!));

        Assert.Equal("factory", exception.ParamName);
        Assert.False(registry.IsRegistered("sql"));
    }

    /// <summary>
    /// Verifies that registering a <see langword="null"/> creator is rejected.
    /// </summary>
    [Fact]
    public void Register_Throws_WhenCreatorIsNull()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();

        var exception =
            Assert.Throws<ArgumentNullException>(() => registry.Register("sql", (Func<INamedFactory>)null!));

        Assert.Equal("creator", exception.ParamName);
        Assert.False(registry.IsRegistered("sql"));
    }

    /// <summary>
    /// Verifies that every member that takes a key rejects <see langword="null"/>.
    /// </summary>
    [Fact]
    public void Members_Throw_WhenKeyIsNull()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();
        var factory = new NamedFactory("sql");

        AssertRejectsNullKey(() => registry.Register(null!, factory));
        AssertRejectsNullKey(() => registry.Register(null!, () => factory));
        AssertRejectsNullKey(() => registry.Unregister(null!));
        AssertRejectsNullKey(() => registry.IsRegistered(null!));
        AssertRejectsNullKey(() => registry.Get(null!));
        AssertRejectsNullKey(() => registry.GetOrDefault(null!));
    }

    /// <summary>
    /// Verifies that unregistering removes the factory without invoking its creator and that the key can be
    /// registered again afterwards.
    /// </summary>
    [Fact]
    public void Unregister_RemovesFactory_AndAllowsRegisteringTheKeyAgain()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();
        var creatorCalls = 0;
        registry.Register("sql", () =>
        {
            creatorCalls++;
            return new NamedFactory("old");
        });

        Assert.True(registry.Unregister("sql"));
        Assert.False(registry.IsRegistered("sql"));
        Assert.Null(registry.GetOrDefault("sql"));
        Assert.Equal(0, creatorCalls);

        registry.Register("sql", new NamedFactory("new"));

        Assert.Equal("new", registry.Get("sql").Name);
    }

    /// <summary>
    /// Verifies that unregistering an unknown key reports that nothing was removed.
    /// </summary>
    [Fact]
    public void Unregister_ReturnsFalse_WhenKeyIsNotRegistered()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();

        Assert.False(registry.Unregister("missing"));
    }

    /// <summary>
    /// Verifies that <see cref="AbstractFactoryRegistry{TKey, TFactory}.IsRegistered"/> reports exactly the registered
    /// keys.
    /// </summary>
    [Fact]
    public void IsRegistered_ReportsRegisteredKeys()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();
        registry.Register("sql", new NamedFactory("sql"));

        Assert.True(registry.IsRegistered("sql"));
        Assert.False(registry.IsRegistered("nosql"));
    }

    /// <summary>
    /// Verifies that a new registry has no keys.
    /// </summary>
    [Fact]
    public void Keys_IsEmpty_ForNewRegistry()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();

        Assert.Empty(registry.Keys);
    }

    /// <summary>
    /// Verifies that <see cref="AbstractFactoryRegistry{TKey, TFactory}.Keys"/> returns a snapshot that is not
    /// affected by later registrations.
    /// </summary>
    [Fact]
    public void Keys_ReturnsSnapshotOfRegisteredKeys()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();
        registry.Register("b", new NamedFactory("b"));
        registry.Register("a", () => new NamedFactory("a"));

        var snapshot = registry.Keys;
        registry.Register("c", new NamedFactory("c"));

        Assert.Equal(new[] { "a", "b" }, snapshot.OrderBy(key => key, StringComparer.Ordinal));
        Assert.Equal(new[] { "a", "b", "c" }, registry.Keys.OrderBy(key => key, StringComparer.Ordinal));
    }

    /// <summary>
    /// Verifies that a custom key comparer is used for every lookup and for duplicate detection.
    /// </summary>
    [Fact]
    public void Comparer_IsUsedToMatchKeys()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>(StringComparer.OrdinalIgnoreCase);
        var factory = new NamedFactory("sql");
        registry.Register("SqlServer", factory);

        Assert.Same(factory, registry.Get("sqlserver"));
        Assert.True(registry.IsRegistered("SQLSERVER"));
        Assert.Throws<ArgumentException>(() => registry.Register("SQLSERVER", new NamedFactory("duplicate")));
        Assert.True(registry.Unregister("sqlSERVER"));
        Assert.Empty(registry.Keys);
    }

    /// <summary>
    /// Verifies that the default key comparer is used when no comparer, or a <see langword="null"/> comparer, is
    /// specified.
    /// </summary>
    [Fact]
    public void Comparer_DefaultsToTheDefaultEqualityComparer_WhenNullOrOmitted()
    {
        var withoutComparer = new AbstractFactoryRegistry<string, INamedFactory>();
        var withNullComparer = new AbstractFactoryRegistry<string, INamedFactory>(null);
        withoutComparer.Register("sql", new NamedFactory("sql"));
        withNullComparer.Register("sql", new NamedFactory("sql"));

        Assert.True(withoutComparer.IsRegistered("sql"));
        Assert.False(withoutComparer.IsRegistered("SQL"));
        Assert.True(withNullComparer.IsRegistered("sql"));
        Assert.False(withNullComparer.IsRegistered("SQL"));
    }

    /// <summary>
    /// Verifies that value types, such as enumerations, can be used as keys.
    /// </summary>
    [Fact]
    public void Registry_SupportsValueTypeKeys()
    {
        var registry = new AbstractFactoryRegistry<Theme, INamedFactory>();
        registry.Register(Theme.Light, new NamedFactory("light"));
        registry.Register(Theme.Dark, () => new NamedFactory("dark"));

        Assert.Equal("light", registry.Get(Theme.Light).Name);
        Assert.Equal("dark", registry.Get(Theme.Dark).Name);
        Assert.Null(registry.GetOrDefault((Theme)42));
    }

    /// <summary>
    /// Verifies that the registry can hand out <see cref="AbstractFactory"/> instances that create different product
    /// families.
    /// </summary>
    [Fact]
    public void Get_ReturnsAbstractFactories_ThatCreateDifferentProductFamilies()
    {
        var registry = new AbstractFactoryRegistry<string, AbstractFactory>();
        registry.Register("light", new ThemeFactory("light"));
        registry.Register("dark", () => new ThemeFactory("dark"));

        Assert.Equal("light", registry.Get("light").Create<IWidget>().Theme);
        Assert.Equal("dark", registry.Get("dark").Create<IWidget>().Theme);
    }

    /// <summary>
    /// Verifies that when several threads register the same key at the same time exactly one registration wins and
    /// all the others are rejected.
    /// </summary>
    [Fact]
    public void Register_AcceptsExactlyOneRegistration_WhenSameKeyIsRegisteredConcurrently()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();
        var candidates = Enumerable.Range(0, ConcurrentThreadCount)
            .Select<int, INamedFactory>(index => new NamedFactory($"candidate-{index}"))
            .ToArray();
        var accepted = 0;
        var rejected = 0;

        RunConcurrently(index =>
        {
            try
            {
                registry.Register("contested", candidates[index]);
                Interlocked.Increment(ref accepted);
            }
            catch (ArgumentException)
            {
                Interlocked.Increment(ref rejected);
            }
        });

        Assert.Equal(1, Volatile.Read(ref accepted));
        Assert.Equal(ConcurrentThreadCount - 1, Volatile.Read(ref rejected));
        Assert.Contains(registry.Get("contested"), candidates);
    }

    /// <summary>
    /// Verifies that concurrent registrations of different keys do not lose any registration.
    /// </summary>
    [Fact]
    public void Register_KeepsAllRegistrations_WhenDifferentKeysAreRegisteredConcurrently()
    {
        var registry = new AbstractFactoryRegistry<string, INamedFactory>();

        RunConcurrently(index => registry.Register($"key-{index}", new NamedFactory($"factory-{index}")));

        Assert.Equal(ConcurrentThreadCount, registry.Keys.Count);
        Assert.All(
            Enumerable.Range(0, ConcurrentThreadCount),
            index => Assert.Equal($"factory-{index}", registry.Get($"key-{index}").Name));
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

    private enum Theme
    {
        Light,
        Dark,
    }

    private interface INamedFactory
    {
        string Name { get; }
    }

    private sealed class NamedFactory : INamedFactory
    {
        public NamedFactory(string name)
        {
            Name = name;
        }

        public string Name { get; }
    }

    private interface IWidget
    {
        string Theme { get; }
    }

    private sealed class Widget : IWidget
    {
        public Widget(string theme)
        {
            Theme = theme;
        }

        public string Theme { get; }
    }

    private sealed class ThemeFactory : AbstractFactory
    {
        public ThemeFactory(string theme)
        {
            Register<IWidget>(() => new Widget(theme));
        }
    }
}
