using System.Collections.Concurrent;
using DesignPatterns.Structural;

namespace DesignPatterns.Tests.Structural;

/// <summary>
/// Tests for <see cref="Facade"/>.
/// </summary>
/// <remarks>
/// Every test builds its own facade, so the tests are independent of each other and of the execution order.
/// </remarks>
public class FacadeTests
{
    private const int ConcurrentThreadCount = 16;

    private static readonly TimeSpan ConcurrentTestTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Verifies that registering a creator does not invoke it, so subsystem objects are only built when needed.
    /// </summary>
    [Fact]
    public void Get_DoesNotInvokeCreator_UntilSubsystemIsRequested()
    {
        var creations = 0;
        var facade = new OpenFacade();
        facade.AddCreator(() =>
        {
            creations++;
            return new Engine();
        });

        Assert.Equal(0, creations);

        facade.Resolve<Engine>();

        Assert.Equal(1, creations);
    }

    /// <summary>
    /// Verifies that a creator is invoked only once and that every request returns the object that it built.
    /// </summary>
    [Fact]
    public void Get_InvokesCreatorOnlyOnce_AndReturnsSameSubsystem()
    {
        var creations = 0;
        var facade = new OpenFacade();
        facade.AddCreator(() =>
        {
            creations++;
            return new Engine();
        });

        var first = facade.Resolve<Engine>();
        var second = facade.Resolve<Engine>();

        Assert.Same(first, second);
        Assert.Equal(1, creations);
    }

    /// <summary>
    /// Verifies that requesting a subsystem object does not build the other registered subsystem objects.
    /// </summary>
    [Fact]
    public void Get_CreatesOnlyTheRequestedSubsystem()
    {
        var log = new List<string>();
        var facade = new OpenFacade();
        facade.AddCreator(() =>
        {
            log.Add("engine created");
            return new Engine();
        });
        facade.AddCreator(() =>
        {
            log.Add("radio created");
            return new Radio();
        });

        facade.Resolve<Radio>();

        Assert.Equal(new[] { "radio created" }, log);
    }

    /// <summary>
    /// Verifies that an object that was registered as an instance is returned as is.
    /// </summary>
    [Fact]
    public void Get_ReturnsRegisteredInstance()
    {
        var engine = new Engine();
        var facade = new OpenFacade();
        facade.AddInstance(engine);

        Assert.Same(engine, facade.Resolve<Engine>());
        Assert.Same(engine, facade.Resolve<Engine>());
    }

    /// <summary>
    /// Verifies that a subsystem object that is registered under an interface is requested through that interface.
    /// </summary>
    [Fact]
    public void Get_ReturnsSubsystem_RegisteredUnderItsInterface()
    {
        var facade = new OpenFacade();
        facade.AddCreator<IEngine>(() => new Engine());

        var engine = facade.Resolve<IEngine>();

        Assert.IsType<Engine>(engine);
        Assert.Same(engine, facade.Resolve<IEngine>());
    }

    /// <summary>
    /// Verifies that subsystem types are matched exactly, so the concrete type of an object that is registered under
    /// an interface is not a valid request.
    /// </summary>
    [Fact]
    public void Get_Throws_WhenConcreteTypeIsRequestedForInterfaceRegistration()
    {
        var facade = new OpenFacade();
        facade.AddCreator<IEngine>(() => new Engine());

        Assert.Throws<InvalidOperationException>(() => facade.Resolve<Engine>());
    }

    /// <summary>
    /// Verifies that requesting a subsystem type without a registration fails and names the facade and the type.
    /// </summary>
    [Fact]
    public void Get_Throws_WhenSubsystemIsNotRegistered()
    {
        var facade = new OpenFacade();

        var exception = Assert.Throws<InvalidOperationException>(() => facade.Resolve<Engine>());

        Assert.Contains(typeof(OpenFacade).ToString(), exception.Message);
        Assert.Contains(typeof(Engine).ToString(), exception.Message);
    }

    /// <summary>
    /// Verifies that a creator that returns <see langword="null"/> fails, names the type, and is invoked again by the
    /// next request, because nothing was remembered about the failure.
    /// </summary>
    [Fact]
    public void Get_Throws_WhenCreatorReturnsNull()
    {
        var creations = 0;
        var facade = new OpenFacade();
        facade.AddCreator<Engine>(() =>
        {
            creations++;
            return null!;
        });

        var exception = Assert.Throws<InvalidOperationException>(() => facade.Resolve<Engine>());
        Assert.Throws<InvalidOperationException>(() => facade.Resolve<Engine>());

        Assert.Contains(typeof(Engine).ToString(), exception.Message);
        Assert.Equal(2, creations);
    }

    /// <summary>
    /// Verifies that an exception thrown by a creator reaches the caller as is and that the next request invokes the
    /// creator again instead of remembering the failure.
    /// </summary>
    [Fact]
    public void Get_PropagatesCreatorException_AndInvokesCreatorAgainOnNextRequest()
    {
        var creations = 0;
        var facade = new OpenFacade();
        facade.AddCreator(() =>
        {
            creations++;
            if (creations == 1)
            {
                throw new CreatorFailedException();
            }

            return new Engine();
        });

        Assert.Throws<CreatorFailedException>(() => facade.Resolve<Engine>());
        var engine = facade.Resolve<Engine>();

        Assert.Same(engine, facade.Resolve<Engine>());
        Assert.Equal(2, creations);
    }

    /// <summary>
    /// Verifies that a creator can request the subsystem objects that the new object depends on, and that the
    /// dependency is the same object that every other request returns.
    /// </summary>
    [Fact]
    public void Get_ResolvesDependenciesRequestedByCreators()
    {
        var facade = new OpenFacade();
        facade.AddCreator(() => new Engine());
        facade.AddCreator(() => new Car(facade.Resolve<Engine>()));

        var car = facade.Resolve<Car>();

        Assert.Same(facade.Resolve<Engine>(), car.Engine);
    }

    /// <summary>
    /// Verifies that a creator that requests its own subsystem object fails instead of recursing forever.
    /// </summary>
    [Fact]
    public void Get_Throws_WhenCreatorRequestsItsOwnSubsystem()
    {
        var facade = new OpenFacade();
        facade.AddCreator(() => facade.Resolve<Engine>());

        var exception = Assert.Throws<InvalidOperationException>(() => facade.Resolve<Engine>());

        Assert.Contains(typeof(Engine).ToString(), exception.Message);
    }

    /// <summary>
    /// Verifies that creators that depend on each other fail instead of recursing forever, and that the facade
    /// reports the same problem again later, so a failed creation does not leave it in a stuck state.
    /// </summary>
    [Fact]
    public void Get_Throws_WhenCreatorsDependOnEachOther()
    {
        var facade = new OpenFacade();
        facade.AddCreator(() =>
        {
            facade.Resolve<Radio>();
            return new Engine();
        });
        facade.AddCreator(() =>
        {
            facade.Resolve<Engine>();
            return new Radio();
        });

        var engineException = Assert.Throws<InvalidOperationException>(() => facade.Resolve<Engine>());
        var radioException = Assert.Throws<InvalidOperationException>(() => facade.Resolve<Radio>());
        var repeatedException = Assert.Throws<InvalidOperationException>(() => facade.Resolve<Engine>());

        Assert.Contains(typeof(Engine).ToString(), engineException.Message);
        Assert.Contains(typeof(Radio).ToString(), radioException.Message);
        Assert.Contains(typeof(Engine).ToString(), repeatedException.Message);
    }

    /// <summary>
    /// Verifies that when several threads request the same subsystem object at the same time its creator is invoked
    /// once and every thread receives the same object.
    /// </summary>
    [Fact]
    public void Get_InvokesCreatorOnce_WhenSubsystemIsRequestedConcurrently()
    {
        var creations = 0;
        var facade = new OpenFacade();
        facade.AddCreator(() =>
        {
            Interlocked.Increment(ref creations);

            // Widens the race window, so that the other threads request the object while it is being created.
            Thread.Sleep(50);
            return new Engine();
        });
        var engines = new Engine[ConcurrentThreadCount];

        RunConcurrently(index => engines[index] = facade.Resolve<Engine>());

        Assert.Equal(1, Volatile.Read(ref creations));
        Assert.All(engines, engine => Assert.Same(engines[0], engine));
    }

    /// <summary>
    /// Verifies that when several threads request a subsystem object and its dependency at the same time, both are
    /// built once, nobody deadlocks, and every thread receives the same objects.
    /// </summary>
    [Fact]
    public void Get_CreatesEachSubsystemOnce_WhenDependencyChainIsRequestedConcurrently()
    {
        var engineCreations = 0;
        var carCreations = 0;
        var facade = new OpenFacade();
        facade.AddCreator(() =>
        {
            Interlocked.Increment(ref engineCreations);
            Thread.Sleep(20);
            return new Engine();
        });
        facade.AddCreator(() =>
        {
            Interlocked.Increment(ref carCreations);
            var engine = facade.Resolve<Engine>();
            Thread.Sleep(20);
            return new Car(engine);
        });
        var cars = new Car[ConcurrentThreadCount];

        RunConcurrently(index =>
        {
            // Half of the threads request the dependency first and the others request the dependent object directly.
            if (index % 2 == 0)
            {
                facade.Resolve<Engine>();
            }

            cars[index] = facade.Resolve<Car>();
        });

        Assert.Equal(1, Volatile.Read(ref engineCreations));
        Assert.Equal(1, Volatile.Read(ref carCreations));
        Assert.All(cars, car => Assert.Same(cars[0], car));
        Assert.Same(facade.Resolve<Engine>(), cars[0].Engine);
    }

    /// <summary>
    /// Verifies that registering a second subsystem for a type fails, names the type, and keeps the first
    /// registration, so the rejected creator is never invoked.
    /// </summary>
    [Fact]
    public void Register_Throws_WhenSubsystemTypeIsAlreadyRegistered()
    {
        var acceptedCreations = 0;
        var rejectedCreations = 0;
        var facade = new OpenFacade();
        facade.AddCreator(() =>
        {
            acceptedCreations++;
            return new Engine();
        });

        var exception = Assert.Throws<InvalidOperationException>(() => facade.AddCreator(() =>
        {
            rejectedCreations++;
            return new Engine();
        }));
        facade.Resolve<Engine>();

        Assert.Contains(typeof(Engine).ToString(), exception.Message);
        Assert.Equal(1, acceptedCreations);
        Assert.Equal(0, rejectedCreations);
    }

    /// <summary>
    /// Verifies that a creator and an instance cannot be registered for the same type, in either order.
    /// </summary>
    [Fact]
    public void Register_Throws_WhenCreatorAndInstanceAreRegisteredForTheSameType()
    {
        var instanceFirst = new OpenFacade();
        instanceFirst.AddInstance(new Engine());
        var creatorFirst = new OpenFacade();
        creatorFirst.AddCreator(() => new Engine());

        Assert.Throws<InvalidOperationException>(() => instanceFirst.AddCreator(() => new Engine()));
        Assert.Throws<InvalidOperationException>(() => creatorFirst.AddInstance(new Engine()));
    }

    /// <summary>
    /// Verifies that registering a <see langword="null"/> creator is rejected.
    /// </summary>
    [Fact]
    public void Register_Throws_WhenCreatorIsNull()
    {
        var facade = new OpenFacade();

        var exception = Assert.Throws<ArgumentNullException>(() => facade.AddCreator((Func<Engine>)null!));

        Assert.Equal("creator", exception.ParamName);
    }

    /// <summary>
    /// Verifies that registering a <see langword="null"/> instance is rejected.
    /// </summary>
    [Fact]
    public void Register_Throws_WhenInstanceIsNull()
    {
        var facade = new OpenFacade();

        var exception = Assert.Throws<ArgumentNullException>(() => facade.AddInstance((Engine)null!));

        Assert.Equal("subsystem", exception.ParamName);
    }

    /// <summary>
    /// Verifies that subsystems can still be registered after other subsystem objects were requested.
    /// </summary>
    [Fact]
    public void Register_AcceptsNewSubsystems_AfterOtherSubsystemsWereRequested()
    {
        var facade = new OpenFacade();
        facade.AddCreator(() => new Engine());
        var engine = facade.Resolve<Engine>();

        facade.AddCreator(() => new Car(engine));

        Assert.Same(engine, facade.Resolve<Car>().Engine);
    }

    /// <summary>
    /// Verifies that when several threads register the same type at the same time, using both overloads, exactly one
    /// registration wins and all the others are rejected.
    /// </summary>
    [Fact]
    public void Register_AcceptsExactlyOneRegistration_WhenSameTypeIsRegisteredConcurrently()
    {
        var facade = new OpenFacade();
        var candidates = Enumerable.Range(0, ConcurrentThreadCount).Select(_ => new Engine()).ToArray();
        var accepted = 0;
        var rejected = 0;

        RunConcurrently(index =>
        {
            try
            {
                if (index % 2 == 0)
                {
                    facade.AddInstance(candidates[index]);
                }
                else
                {
                    facade.AddCreator(() => candidates[index]);
                }

                Interlocked.Increment(ref accepted);
            }
            catch (InvalidOperationException)
            {
                Interlocked.Increment(ref rejected);
            }
        });

        Assert.Equal(1, Volatile.Read(ref accepted));
        Assert.Equal(ConcurrentThreadCount - 1, Volatile.Read(ref rejected));
        Assert.Contains(facade.Resolve<Engine>(), candidates);
    }

    /// <summary>
    /// Verifies that a derived facade coordinates its subsystem objects for each operation and builds each of them
    /// when it is first needed and only once.
    /// </summary>
    [Fact]
    public void Operation_CreatesSubsystemsOnDemand_AndReusesThemAcrossCalls()
    {
        var log = new List<string>();
        var facade = new CheckoutFacade(log);

        Assert.True(facade.PlaceOrder("book", 12));
        Assert.True(facade.PlaceOrder("pen", 3));

        Assert.Equal(
            new[]
            {
                "inventory created",
                "reserved book",
                "payment gateway created",
                "charged 12",
                "reserved pen",
                "charged 3",
            },
            log);
    }

    /// <summary>
    /// Verifies that an operation that ends early never builds the subsystem objects that it did not need.
    /// </summary>
    [Fact]
    public void Operation_DoesNotCreateSubsystemsThatItDoesNotNeed()
    {
        var log = new List<string>();
        var facade = new CheckoutFacade(log);

        Assert.False(facade.PlaceOrder("out of stock", 9));

        Assert.Equal(new[] { "inventory created", "rejected out of stock" }, log);
    }

    /// <summary>
    /// Verifies that facades of the same type do not share their subsystem objects.
    /// </summary>
    [Fact]
    public void Facades_DoNotShareSubsystems()
    {
        var log = new List<string>();
        var first = new CheckoutFacade(log);
        var second = new CheckoutFacade(log);

        first.PlaceOrder("book", 1);
        second.PlaceOrder("book", 1);

        Assert.Equal(2, log.Count(entry => entry == "inventory created"));
    }

    /// <summary>
    /// Verifies that disposing the facade disposes the subsystem objects that it created, in the reverse order in
    /// which they were created.
    /// </summary>
    [Fact]
    public void Dispose_DisposesCreatedSubsystemsInReverseOrderOfCreation()
    {
        var log = new List<string>();
        var facade = new OpenFacade();
        facade.AddCreator(() => new Alpha(log));
        facade.AddCreator(() => new Beta(log));
        facade.AddCreator(() => new Gamma(log));
        facade.Resolve<Beta>();
        facade.Resolve<Gamma>();
        facade.Resolve<Alpha>();

        facade.Dispose();

        Assert.Equal(new[] { "Alpha disposed", "Gamma disposed", "Beta disposed" }, log);
    }

    /// <summary>
    /// Verifies that a subsystem object is disposed before the subsystem objects that its creator requested, because
    /// those are completed first.
    /// </summary>
    [Fact]
    public void Dispose_DisposesSubsystemBeforeTheSubsystemsItDependsOn()
    {
        var log = new List<string>();
        var facade = new OpenFacade();
        facade.AddCreator(() => new Alpha(log));
        facade.AddCreator(() =>
        {
            facade.Resolve<Alpha>();
            return new Beta(log);
        });
        facade.Resolve<Beta>();

        facade.Dispose();

        Assert.Equal(new[] { "Beta disposed", "Alpha disposed" }, log);
    }

    /// <summary>
    /// Verifies that disposing the facade does not build the subsystem objects that were never requested.
    /// </summary>
    [Fact]
    public void Dispose_DoesNotCreateSubsystemsThatWereNeverRequested()
    {
        var creations = 0;
        var facade = new OpenFacade();
        facade.AddCreator(() =>
        {
            creations++;
            return new Alpha(new List<string>());
        });

        facade.Dispose();

        Assert.Equal(0, creations);
    }

    /// <summary>
    /// Verifies that the facade never disposes an object that was registered as an instance, because the caller owns
    /// it.
    /// </summary>
    [Fact]
    public void Dispose_DoesNotDisposeRegisteredInstances()
    {
        var log = new List<string>();
        var instance = new Alpha(log);
        var facade = new OpenFacade();
        facade.AddInstance(instance);
        facade.AddCreator(() => new Beta(log));
        facade.Resolve<Alpha>();
        facade.Resolve<Beta>();

        facade.Dispose();

        Assert.Equal(new[] { "Beta disposed" }, log);
        Assert.Equal(0, instance.DisposeCount);
    }

    /// <summary>
    /// Verifies that an existing object that a creator returns is owned by the facade, which is how the facade is
    /// made to dispose an object that it did not build.
    /// </summary>
    [Fact]
    public void Dispose_DisposesExistingObjectReturnedByCreator()
    {
        var existing = new Alpha(new List<string>());
        var facade = new OpenFacade();
        facade.AddCreator(() => existing);
        facade.Resolve<Alpha>();

        facade.Dispose();

        Assert.Equal(1, existing.DisposeCount);
    }

    /// <summary>
    /// Verifies that an object that is returned by several creators, for example under an interface and under its
    /// concrete type, is disposed only once.
    /// </summary>
    [Fact]
    public void Dispose_DisposesSharedObjectOnce_WhenSeveralCreatorsReturnIt()
    {
        var shared = new Alpha(new List<string>());
        var facade = new OpenFacade();
        facade.AddCreator<IResource>(() => shared);
        facade.AddCreator(() => shared);
        facade.Resolve<IResource>();
        facade.Resolve<Alpha>();

        facade.Dispose();

        Assert.Equal(1, shared.DisposeCount);
    }

    /// <summary>
    /// Verifies that an object that is registered as an instance is not disposed even when a creator returns it as
    /// well, whichever of the two is registered first.
    /// </summary>
    [Fact]
    public void Dispose_DoesNotDisposeRegisteredInstance_WhenCreatorReturnsItAsWell()
    {
        var sharedWithInstanceFirst = new Alpha(new List<string>());
        var instanceFirst = new OpenFacade();
        instanceFirst.AddInstance(sharedWithInstanceFirst);
        instanceFirst.AddCreator<IResource>(() => sharedWithInstanceFirst);
        instanceFirst.Resolve<IResource>();

        var sharedWithCreatorFirst = new Alpha(new List<string>());
        var creatorFirst = new OpenFacade();
        creatorFirst.AddCreator<IResource>(() => sharedWithCreatorFirst);
        creatorFirst.Resolve<IResource>();
        creatorFirst.AddInstance(sharedWithCreatorFirst);

        instanceFirst.Dispose();
        creatorFirst.Dispose();

        Assert.Equal(0, sharedWithInstanceFirst.DisposeCount);
        Assert.Equal(0, sharedWithCreatorFirst.DisposeCount);
    }

    /// <summary>
    /// Verifies that subsystem objects that do not implement <see cref="IDisposable"/> are left alone.
    /// </summary>
    [Fact]
    public void Dispose_IgnoresSubsystemsThatAreNotDisposable()
    {
        var facade = new OpenFacade();
        facade.AddCreator(() => new Engine());
        facade.Resolve<Engine>();

        var exception = Record.Exception(() => facade.Dispose());

        Assert.Null(exception);
        Assert.True(facade.IsDisposed);
    }

    /// <summary>
    /// Verifies that disposing the facade again has no effect.
    /// </summary>
    [Fact]
    public void Dispose_DisposesEachSubsystemOnce_WhenCalledRepeatedly()
    {
        var log = new List<string>();
        var facade = new OpenFacade();
        facade.AddCreator(() => new Alpha(log));
        facade.Resolve<Alpha>();

        facade.Dispose();
        facade.Dispose();

        Assert.Equal(new[] { "Alpha disposed" }, log);
    }

    /// <summary>
    /// Verifies that when several threads dispose the facade at the same time each subsystem object is disposed once.
    /// </summary>
    [Fact]
    public void Dispose_DisposesEachSubsystemOnce_WhenCalledConcurrently()
    {
        var log = new List<string>();
        var alpha = new Alpha(log);
        var beta = new Beta(log);
        var facade = new OpenFacade();
        facade.AddCreator(() => alpha);
        facade.AddCreator(() => beta);
        facade.Resolve<Alpha>();
        facade.Resolve<Beta>();

        RunConcurrently(_ => facade.Dispose());

        Assert.Equal(1, alpha.DisposeCount);
        Assert.Equal(1, beta.DisposeCount);
    }

    /// <summary>
    /// Verifies that a subsystem object that fails to dispose does not prevent the others from being disposed, and
    /// that all the failures are reported together, in the order in which they happened.
    /// </summary>
    [Fact]
    public void Dispose_DisposesAllSubsystemsAndThrowsAggregateException_WhenSubsystemsFail()
    {
        var log = new List<string>();
        var alphaFailure = new InvalidOperationException("Alpha failed.");
        var gammaFailure = new InvalidOperationException("Gamma failed.");
        var facade = new OpenFacade();
        facade.AddCreator(() => new Alpha(log) { DisposeFailure = alphaFailure });
        facade.AddCreator(() => new Beta(log));
        facade.AddCreator(() => new Gamma(log) { DisposeFailure = gammaFailure });
        facade.Resolve<Alpha>();
        facade.Resolve<Beta>();
        facade.Resolve<Gamma>();

        var exception = Assert.Throws<AggregateException>(() => facade.Dispose());

        Assert.Equal(new[] { "Gamma disposed", "Beta disposed", "Alpha disposed" }, log);
        Assert.Collection(
            exception.InnerExceptions,
            inner => Assert.Same(gammaFailure, inner),
            inner => Assert.Same(alphaFailure, inner));
        Assert.True(facade.IsDisposed);
        Assert.Contains(typeof(OpenFacade).ToString(), exception.Message);
    }

    /// <summary>
    /// Verifies that once a disposal has reported its failures, disposing the facade again does not report them
    /// again or dispose anything twice.
    /// </summary>
    [Fact]
    public void Dispose_DoesNothing_AfterDisposalFailed()
    {
        var alpha = new Alpha(new List<string>()) { DisposeFailure = new InvalidOperationException("Alpha failed.") };
        var facade = new OpenFacade();
        facade.AddCreator(() => alpha);
        facade.Resolve<Alpha>();
        Assert.Throws<AggregateException>(() => facade.Dispose());

        var exception = Record.Exception(() => facade.Dispose());

        Assert.Null(exception);
        Assert.Equal(1, alpha.DisposeCount);
    }

    /// <summary>
    /// Verifies that the facade runs the disposal logic of a derived class first and disposes its subsystem objects
    /// when the derived class calls the base implementation.
    /// </summary>
    [Fact]
    public void Dispose_RunsDerivedDisposalBeforeSubsystemsAreDisposed()
    {
        var log = new List<string>();
        var facade = new CleanupFacade(log);
        facade.Touch();

        facade.Dispose();

        Assert.Equal(new[] { "cleanup (disposing: True)", "Alpha disposed" }, log);
    }

    /// <summary>
    /// Verifies that a creator that disposes the facade makes the request fail, and that the object that it
    /// returned is disposed because the facade can no longer own it.
    /// </summary>
    [Fact]
    public void Get_Throws_AndDisposesNewSubsystem_WhenCreatorDisposesTheFacade()
    {
        var created = new Alpha(new List<string>());
        var facade = new OpenFacade();
        facade.AddCreator(() =>
        {
            facade.Dispose();
            return created;
        });

        Assert.Throws<ObjectDisposedException>(() => facade.Resolve<Alpha>());

        Assert.True(facade.IsDisposed);
        Assert.Equal(1, created.DisposeCount);
    }

    /// <summary>
    /// Verifies that requesting a subsystem object after the facade was disposed fails, whether or not the object
    /// had been created or even registered.
    /// </summary>
    [Fact]
    public void Get_Throws_AfterFacadeIsDisposed()
    {
        var facade = new OpenFacade();
        facade.AddCreator(() => new Engine());
        facade.AddCreator(() => new Radio());
        facade.Resolve<Engine>();
        facade.Dispose();

        var created = Assert.Throws<ObjectDisposedException>(() => facade.Resolve<Engine>());
        var notCreated = Assert.Throws<ObjectDisposedException>(() => facade.Resolve<Radio>());
        var notRegistered = Assert.Throws<ObjectDisposedException>(() => facade.Resolve<Car>());

        Assert.Equal(typeof(OpenFacade).FullName, created.ObjectName);
        Assert.Equal(typeof(OpenFacade).FullName, notCreated.ObjectName);
        Assert.Equal(typeof(OpenFacade).FullName, notRegistered.ObjectName);
    }

    /// <summary>
    /// Verifies that registering a subsystem after the facade was disposed fails.
    /// </summary>
    [Fact]
    public void Register_Throws_AfterFacadeIsDisposed()
    {
        var facade = new OpenFacade();
        facade.Dispose();

        var creatorException = Assert.Throws<ObjectDisposedException>(() => facade.AddCreator(() => new Engine()));
        var instanceException = Assert.Throws<ObjectDisposedException>(() => facade.AddInstance(new Engine()));

        Assert.Equal(typeof(OpenFacade).FullName, creatorException.ObjectName);
        Assert.Equal(typeof(OpenFacade).FullName, instanceException.ObjectName);
    }

    /// <summary>
    /// Verifies that <see cref="Facade.IsDisposed"/> becomes <see langword="true"/> when the facade is disposed.
    /// </summary>
    [Fact]
    public void IsDisposed_IsTrue_OnlyAfterFacadeIsDisposed()
    {
        var facade = new OpenFacade();

        Assert.False(facade.IsDisposed);

        facade.Dispose();

        Assert.True(facade.IsDisposed);
    }

    /// <summary>
    /// Verifies that the check that derived classes use for operations that do not request a subsystem object fails
    /// only after the facade was disposed.
    /// </summary>
    [Fact]
    public void ThrowIfDisposed_Throws_OnlyAfterFacadeIsDisposed()
    {
        var facade = new OpenFacade();

        facade.EnsureNotDisposed();
        facade.Dispose();

        var exception = Assert.Throws<ObjectDisposedException>(() => facade.EnsureNotDisposed());
        Assert.Equal(typeof(OpenFacade).FullName, exception.ObjectName);
    }

    private static void RunConcurrently(Action<int> action)
    {
        var failures = new ConcurrentQueue<Exception>();
        using var startSignal = new Barrier(ConcurrentThreadCount);

        // Background threads, so that a deadlock fails the test instead of keeping the test host alive.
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
            })
            {
                IsBackground = true,
            })
            .ToArray();

        foreach (var thread in threads)
        {
            thread.Start();
        }

        foreach (var thread in threads)
        {
            Assert.True(thread.Join(ConcurrentTestTimeout),
                "A thread did not finish in time, which suggests a deadlock.");
        }

        Assert.Empty(failures);
    }

    private sealed class OpenFacade : Facade
    {
        public void AddCreator<TSubsystem>(Func<TSubsystem> creator) where TSubsystem : class
        {
            Register<TSubsystem>(creator);
        }

        public void AddInstance<TSubsystem>(TSubsystem subsystem) where TSubsystem : class
        {
            Register<TSubsystem>(subsystem);
        }

        public TSubsystem Resolve<TSubsystem>() where TSubsystem : class
        {
            return Get<TSubsystem>();
        }

        public void EnsureNotDisposed()
        {
            ThrowIfDisposed();
        }
    }

    private sealed class CheckoutFacade : Facade
    {
        public CheckoutFacade(List<string> log)
        {
            Register<Inventory>(() => new Inventory(log));
            Register<PaymentGateway>(() => new PaymentGateway(log));
        }

        public bool PlaceOrder(string item, int price)
        {
            if (!Get<Inventory>().Reserve(item))
            {
                return false;
            }

            Get<PaymentGateway>().Charge(price);
            return true;
        }
    }

    private sealed class CleanupFacade : Facade
    {
        private readonly List<string> _log;

        public CleanupFacade(List<string> log)
        {
            _log = log;
            Register<Alpha>(() => new Alpha(log));
        }

        public void Touch()
        {
            Get<Alpha>();
        }

        protected override void Dispose(bool disposing)
        {
            _log.Add($"cleanup (disposing: {disposing})");
            base.Dispose(disposing);
        }
    }

    private interface IEngine
    {
    }

    private sealed class Engine : IEngine
    {
    }

    private sealed class Radio
    {
    }

    private sealed class Car
    {
        public Car(Engine engine)
        {
            Engine = engine;
        }

        public Engine Engine { get; }
    }

    private sealed class Inventory
    {
        private readonly List<string> _log;

        public Inventory(List<string> log)
        {
            _log = log;
            _log.Add("inventory created");
        }

        public bool Reserve(string item)
        {
            var available = item != "out of stock";
            _log.Add(available ? $"reserved {item}" : $"rejected {item}");
            return available;
        }
    }

    private sealed class PaymentGateway
    {
        private readonly List<string> _log;

        public PaymentGateway(List<string> log)
        {
            _log = log;
            _log.Add("payment gateway created");
        }

        public void Charge(int price)
        {
            _log.Add($"charged {price}");
        }
    }

    private interface IResource
    {
    }

    private abstract class Resource : IDisposable
    {
        private readonly List<string> _log;
        private int _disposeCount;

        protected Resource(List<string> log)
        {
            _log = log;
        }

        public int DisposeCount
        {
            get { return Volatile.Read(ref _disposeCount); }
        }

        public Exception? DisposeFailure { get; init; }

        public void Dispose()
        {
            Interlocked.Increment(ref _disposeCount);

            lock (_log)
            {
                _log.Add($"{GetType().Name} disposed");
            }

            if (DisposeFailure != null)
            {
                throw DisposeFailure;
            }
        }
    }

    private sealed class Alpha : Resource, IResource
    {
        public Alpha(List<string> log) : base(log)
        {
        }
    }

    private sealed class Beta : Resource
    {
        public Beta(List<string> log) : base(log)
        {
        }
    }

    private sealed class Gamma : Resource
    {
        public Gamma(List<string> log) : base(log)
        {
        }
    }

    private sealed class CreatorFailedException : Exception
    {
    }
}
