using System.Collections.Concurrent;
using DesignPatterns.Structural;

namespace DesignPatterns.Tests.Structural;

/// <summary>
/// Tests for <see cref="DecoratorPipeline{TComponent}"/>.
/// </summary>
/// <remarks>
/// Every test creates its own pipeline, components and decorators, so the tests are independent of each other and of
/// the test execution order.
/// </remarks>
public class DecoratorPipelineTests
{
    private const int ConcurrentThreadCount = 16;
    private const int OperationsPerThread = 50;

    /// <summary>
    /// Verifies that a new pipeline has no decorator factories.
    /// </summary>
    [Fact]
    public void Count_IsZero_ForNewPipeline()
    {
        var pipeline = new DecoratorPipeline<IGreeter>();

        Assert.Equal(0, pipeline.Count);
    }

    /// <summary>
    /// Verifies that the count grows with every decorator factory that is added.
    /// </summary>
    [Fact]
    public void Count_GrowsWithEveryAddedFactory()
    {
        var pipeline = new DecoratorPipeline<IGreeter>();

        pipeline.Add(inner => new ExclamationDecorator(inner));
        Assert.Equal(1, pipeline.Count);

        pipeline.Add(inner => new BracketDecorator(inner));
        pipeline.Add(inner => inner);
        Assert.Equal(3, pipeline.Count);
    }

    /// <summary>
    /// Verifies that adding a factory returns the pipeline itself, so that calls can be chained.
    /// </summary>
    [Fact]
    public void Add_ReturnsSamePipeline()
    {
        var pipeline = new DecoratorPipeline<IGreeter>();

        Assert.Same(pipeline, pipeline.Add(inner => inner));
    }

    /// <summary>
    /// Verifies that a null decorator factory is rejected and leaves the pipeline unchanged.
    /// </summary>
    [Fact]
    public void Add_ThrowsArgumentNullException_WhenFactoryIsNull()
    {
        var pipeline = new DecoratorPipeline<IGreeter>();

        Assert.Throws<ArgumentNullException>("decoratorFactory", () => pipeline.Add(null!));
        Assert.Equal(0, pipeline.Count);
    }

    /// <summary>
    /// Verifies that an empty pipeline returns the component it is given.
    /// </summary>
    [Fact]
    public void Apply_ReturnsSameComponent_WhenPipelineIsEmpty()
    {
        var greeter = new Greeter();

        Assert.Same(greeter, new DecoratorPipeline<IGreeter>().Apply(greeter));
    }

    /// <summary>
    /// Verifies that the component is wrapped in the decorator that a factory creates.
    /// </summary>
    [Fact]
    public void Apply_WrapsComponent_InDecoratorOfFactory()
    {
        var greeter = new Greeter();
        var pipeline = new DecoratorPipeline<IGreeter>().Add(inner => new ExclamationDecorator(inner));

        var decorated = pipeline.Apply(greeter);

        Assert.IsType<ExclamationDecorator>(decorated);
        Assert.Same(greeter, Decorator<IGreeter>.Unwrap(decorated));
        Assert.Equal("Hello, Ada!", decorated.Greet("Ada"));
    }

    /// <summary>
    /// Verifies that the decorator that was added first is the outermost one and the one added last wraps the
    /// component directly.
    /// </summary>
    [Fact]
    public void Apply_MakesFirstAddedDecoratorOutermost()
    {
        var greeter = new Greeter();
        var pipeline = new DecoratorPipeline<IGreeter>()
            .Add(inner => new ExclamationDecorator(inner))
            .Add(inner => new BracketDecorator(inner))
            .Add(inner => new CountingDecorator(inner));

        var decorated = pipeline.Apply(greeter);

        Assert.Collection(
            Decorator<IGreeter>.GetLayers(decorated),
            layer => Assert.IsType<ExclamationDecorator>(layer),
            layer => Assert.IsType<BracketDecorator>(layer),
            layer => Assert.IsType<CountingDecorator>(layer),
            layer => Assert.Same(greeter, layer));
        Assert.Equal("[Hello, Ada]!", decorated.Greet("Ada"));
    }

    /// <summary>
    /// Verifies that reversing the order in which the factories were added reverses the order of the layers.
    /// </summary>
    [Fact]
    public void Apply_ProducesDifferentStack_WhenFactoriesAreAddedInOtherOrder()
    {
        var greeter = new Greeter();
        var exclaimingFirst = new DecoratorPipeline<IGreeter>()
            .Add(inner => new ExclamationDecorator(inner))
            .Add(inner => new BracketDecorator(inner));
        var bracketingFirst = new DecoratorPipeline<IGreeter>()
            .Add(inner => new BracketDecorator(inner))
            .Add(inner => new ExclamationDecorator(inner));

        Assert.Equal("[Hello, Ada]!", exclaimingFirst.Apply(greeter).Greet("Ada"));
        Assert.Equal("[Hello, Ada!]", bracketingFirst.Apply(greeter).Greet("Ada"));
    }

    /// <summary>
    /// Verifies that the factories are invoked from the last one added to the first one.
    /// </summary>
    [Fact]
    public void Apply_InvokesFactories_FromLastAddedToFirstAdded()
    {
        var invocations = new List<int>();
        var pipeline = new DecoratorPipeline<IGreeter>()
            .Add(inner => Record(invocations, 0, inner))
            .Add(inner => Record(invocations, 1, inner))
            .Add(inner => Record(invocations, 2, inner));

        pipeline.Apply(new Greeter());

        Assert.Equal(new[] { 2, 1, 0 }, invocations);
    }

    /// <summary>
    /// Verifies that the factory added last receives the plain component and every other factory receives the
    /// stack that the factories added after it have built.
    /// </summary>
    [Fact]
    public void Apply_PassesStackBuiltSoFar_ToEachFactory()
    {
        var greeter = new Greeter();
        IGreeter? receivedByFirst = null;
        IGreeter? receivedByLast = null;
        var pipeline = new DecoratorPipeline<IGreeter>()
            .Add(inner =>
            {
                receivedByFirst = inner;
                return new ExclamationDecorator(inner);
            })
            .Add(inner =>
            {
                receivedByLast = inner;
                return new BracketDecorator(inner);
            });

        var decorated = pipeline.Apply(greeter);

        Assert.Same(greeter, receivedByLast);
        var bracket = Assert.IsAssignableFrom<IDecorator<IGreeter>>(receivedByFirst);
        Assert.Same(greeter, bracket.Component);
        Assert.Same(receivedByFirst, Decorator<IGreeter>.GetLayers(decorated)[1]);
    }

    /// <summary>
    /// Verifies that every call creates new decorators, so the stacks of different calls do not share state.
    /// </summary>
    [Fact]
    public void Apply_CreatesNewDecorators_OnEveryCall()
    {
        var greeter = new Greeter();
        var created = new List<CountingDecorator>();
        var pipeline = new DecoratorPipeline<IGreeter>().Add(inner =>
        {
            var decorator = new CountingDecorator(inner);
            created.Add(decorator);
            return decorator;
        });

        var first = pipeline.Apply(greeter);
        var second = pipeline.Apply(greeter);
        first.Greet("Ada");
        first.Greet("Grace");
        second.Greet("Ada");

        Assert.NotSame(first, second);
        Assert.Equal(2, created.Count);
        Assert.Equal([2, 1], created.Select(decorator => decorator.Calls));
    }

    /// <summary>
    /// Verifies that one pipeline can decorate any number of different components.
    /// </summary>
    [Fact]
    public void Apply_DecoratesDifferentComponents_WithSamePipeline()
    {
        var casual = new Greeter();
        var formal = new FormalGreeter();
        var pipeline = new DecoratorPipeline<IGreeter>().Add(inner => new ExclamationDecorator(inner));

        var decoratedCasual = pipeline.Apply(casual);
        var decoratedFormal = pipeline.Apply(formal);

        Assert.Equal("Hello, Ada!", decoratedCasual.Greet("Ada"));
        Assert.Equal("Good day, Ada!", decoratedFormal.Greet("Ada"));
        Assert.Same(casual, Decorator<IGreeter>.Unwrap(decoratedCasual));
        Assert.Same(formal, Decorator<IGreeter>.Unwrap(decoratedFormal));
    }

    /// <summary>
    /// Verifies that applying the pipeline does not modify the component, which can still be used undecorated.
    /// </summary>
    [Fact]
    public void Apply_DoesNotModifyComponent()
    {
        var greeter = new Greeter();
        var pipeline = new DecoratorPipeline<IGreeter>()
            .Add(inner => new ExclamationDecorator(inner))
            .Add(inner => new BracketDecorator(inner));

        pipeline.Apply(greeter);

        Assert.Equal("Hello, Ada", greeter.Greet("Ada"));
    }

    /// <summary>
    /// Verifies that factories added after a component was decorated do not affect that component's stack.
    /// </summary>
    [Fact]
    public void Add_DoesNotAffectStacksThatWereBuiltBefore()
    {
        var greeter = new Greeter();
        var pipeline = new DecoratorPipeline<IGreeter>().Add(inner => new ExclamationDecorator(inner));
        var before = pipeline.Apply(greeter);

        pipeline.Add(inner => new BracketDecorator(inner));
        var after = pipeline.Apply(greeter);

        Assert.Equal("Hello, Ada!", before.Greet("Ada"));
        Assert.Equal("[Hello, Ada]!", after.Greet("Ada"));
    }

    /// <summary>
    /// Verifies that a factory can leave the component undecorated by returning what it received.
    /// </summary>
    [Fact]
    public void Apply_SkipsLayer_WhenFactoryReturnsItsInput()
    {
        var greeter = new Greeter();
        var onlyPassThrough = new DecoratorPipeline<IGreeter>().Add(inner => inner);
        var withPassThrough = new DecoratorPipeline<IGreeter>()
            .Add(inner => new ExclamationDecorator(inner))
            .Add(inner => inner)
            .Add(inner => new BracketDecorator(inner));

        Assert.Same(greeter, onlyPassThrough.Apply(greeter));
        Assert.Collection(
            Decorator<IGreeter>.GetLayers(withPassThrough.Apply(greeter)),
            layer => Assert.IsType<ExclamationDecorator>(layer),
            layer => Assert.IsType<BracketDecorator>(layer),
            layer => Assert.Same(greeter, layer));
    }

    /// <summary>
    /// Verifies that a null component is rejected before any factory runs.
    /// </summary>
    [Fact]
    public void Apply_ThrowsArgumentNullException_WhenComponentIsNull()
    {
        var invoked = false;
        var pipeline = new DecoratorPipeline<IGreeter>().Add(inner =>
        {
            invoked = true;
            return inner;
        });

        Assert.Throws<ArgumentNullException>("component", () => pipeline.Apply(null!));
        Assert.False(invoked);
    }

    /// <summary>
    /// Verifies that a factory that returns null is reported with its position and that the factories added before
    /// it, which would have wrapped its result, are not invoked.
    /// </summary>
    [Fact]
    public void Apply_ThrowsInvalidOperationException_WhenFactoryReturnsNull()
    {
        var outerFactoryInvoked = false;
        var pipeline = new DecoratorPipeline<IGreeter>()
            .Add(inner =>
            {
                outerFactoryInvoked = true;
                return new BracketDecorator(inner);
            })
            .Add(_ => null!)
            .Add(inner => new ExclamationDecorator(inner));

        var exception = Assert.Throws<InvalidOperationException>(() => pipeline.Apply(new Greeter()));

        Assert.Contains("index 1", exception.Message);
        Assert.False(outerFactoryInvoked);
    }

    /// <summary>
    /// Verifies that an exception thrown by a factory propagates to the caller and does not affect the pipeline.
    /// </summary>
    [Fact]
    public void Apply_PropagatesExceptionOfFactory_AndRemainsUsable()
    {
        var failing = true;
        var pipeline = new DecoratorPipeline<IGreeter>()
            .Add(inner => new BracketDecorator(inner))
            .Add(inner => failing ? throw new NotSupportedException("boom") : new ExclamationDecorator(inner));

        var exception = Assert.Throws<NotSupportedException>(() => pipeline.Apply(new Greeter()));
        failing = false;

        Assert.Equal("boom", exception.Message);
        Assert.Equal("[Hello, Ada!]", pipeline.Apply(new Greeter()).Greet("Ada"));
    }

    /// <summary>
    /// Verifies that factories added from multiple threads at the same time are all kept, each exactly once.
    /// </summary>
    [Fact]
    public void Add_KeepsEveryFactory_WhenCalledConcurrently()
    {
        var invoked = new ConcurrentBag<int>();
        var pipeline = new DecoratorPipeline<IGreeter>();

        RunConcurrently(thread =>
        {
            for (var i = 0; i < OperationsPerThread; i++)
            {
                var id = (thread * OperationsPerThread) + i;
                pipeline.Add(inner =>
                {
                    invoked.Add(id);
                    return inner;
                });
            }
        });
        pipeline.Apply(new Greeter());

        const int total = ConcurrentThreadCount * OperationsPerThread;
        Assert.Equal(total, pipeline.Count);
        Assert.Equal(Enumerable.Range(0, total), invoked.OrderBy(id => id));
    }

    /// <summary>
    /// Verifies that concurrent calls create independent stacks around the same component.
    /// </summary>
    [Fact]
    public void Apply_CreatesIndependentStacks_WhenCalledConcurrently()
    {
        var greeter = new Greeter();
        var pipeline = new DecoratorPipeline<IGreeter>()
            .Add(inner => new ExclamationDecorator(inner))
            .Add(inner => new CountingDecorator(inner));

        RunConcurrently(_ =>
        {
            for (var i = 0; i < OperationsPerThread; i++)
            {
                var decorated = pipeline.Apply(greeter);
                var layers = Decorator<IGreeter>.GetLayers(decorated);

                Assert.Equal("Hello, Ada!", decorated.Greet("Ada"));
                Assert.Equal(1, Assert.IsType<CountingDecorator>(layers[1]).Calls);
                Assert.Same(greeter, layers[2]);
            }
        });
    }

    /// <summary>
    /// Verifies that a call made while other threads add factories uses a consistent list of factories, which never
    /// shrinks from one call to the next.
    /// </summary>
    [Fact]
    public void Apply_UsesConsistentListOfFactories_WhileFactoriesAreAdded()
    {
        var pipeline = new DecoratorPipeline<IGreeter>();

        RunConcurrently(thread =>
        {
            var previousLayerCount = 1;
            for (var i = 0; i < OperationsPerThread; i++)
            {
                if (thread % 2 == 0)
                {
                    pipeline.Add(inner => new ExclamationDecorator(inner));
                    continue;
                }

                var decorated = pipeline.Apply(new Greeter());
                var layerCount = Decorator<IGreeter>.GetLayers(decorated).Count;

                Assert.Equal("Hello, Ada" + new string('!', layerCount - 1), decorated.Greet("Ada"));
                Assert.True(layerCount >= previousLayerCount);
                previousLayerCount = layerCount;
            }
        });

        const int addedFactories = ConcurrentThreadCount / 2 * OperationsPerThread;
        Assert.Equal(addedFactories, pipeline.Count);
        Assert.Equal(addedFactories + 1, Decorator<IGreeter>.GetLayers(pipeline.Apply(new Greeter())).Count);
    }

    private static IGreeter Record(List<int> invocations, int id, IGreeter inner)
    {
        invocations.Add(id);
        return inner;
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

    private interface IGreeter
    {
        string Greet(string name);
    }

    private sealed class Greeter : IGreeter
    {
        public string Greet(string name)
        {
            return $"Hello, {name}";
        }
    }

    private sealed class FormalGreeter : IGreeter
    {
        public string Greet(string name)
        {
            return $"Good day, {name}";
        }
    }

    private sealed class ExclamationDecorator : Decorator<IGreeter>, IGreeter
    {
        public ExclamationDecorator(IGreeter greeter) : base(greeter)
        {
        }

        public string Greet(string name)
        {
            return $"{Component.Greet(name)}!";
        }
    }

    private sealed class BracketDecorator : Decorator<IGreeter>, IGreeter
    {
        public BracketDecorator(IGreeter greeter) : base(greeter)
        {
        }

        public string Greet(string name)
        {
            return $"[{Component.Greet(name)}]";
        }
    }

    // Counts its own calls, so that tests can tell whether stacks share a decorator.
    private sealed class CountingDecorator : Decorator<IGreeter>, IGreeter
    {
        private int _calls;

        public CountingDecorator(IGreeter greeter) : base(greeter)
        {
        }

        public int Calls
        {
            get { return Volatile.Read(ref _calls); }
        }

        public string Greet(string name)
        {
            Interlocked.Increment(ref _calls);
            return Component.Greet(name);
        }
    }
}
