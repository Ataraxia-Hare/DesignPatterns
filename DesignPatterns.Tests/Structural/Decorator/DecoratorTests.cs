using DesignPatterns.Structural;

namespace DesignPatterns.Tests.Structural;

/// <summary>
/// Tests for <see cref="Decorator{TComponent}"/> and <see cref="IDecorator{TComponent}"/>.
/// </summary>
/// <remarks>
/// Every test creates its own components and decorators, so the tests are independent of each other and of the test
/// execution order.
/// </remarks>
public class DecoratorTests
{
    private const int ConcurrentThreadCount = 16;

    /// <summary>
    /// Verifies that a null component is rejected.
    /// </summary>
    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenComponentIsNull()
    {
        Assert.Throws<ArgumentNullException>("component", () => new ExclamationDecorator(null!));
    }

    /// <summary>
    /// Verifies that a derived class can reach the wrapped component, which is wrapped as is and not copied.
    /// </summary>
    [Fact]
    public void Component_ReturnsWrappedComponent_ToDerivedClass()
    {
        var greeter = new Greeter();
        var decorator = new ExclamationDecorator(greeter);

        Assert.Same(greeter, decorator.Wrapped);
    }

    /// <summary>
    /// Verifies that the wrapped component can be read through <see cref="IDecorator{TComponent}"/>.
    /// </summary>
    [Fact]
    public void Component_ReturnsWrappedComponent_ThroughIDecorator()
    {
        var greeter = new Greeter();
        IDecorator<IGreeter> decorator = new ExclamationDecorator(greeter);

        Assert.Same(greeter, decorator.Component);
    }

    /// <summary>
    /// Verifies that a decorator forwards the call to its component and adds its own behavior to the result.
    /// </summary>
    [Fact]
    public void Operation_ForwardsToComponent_AndAddsBehavior()
    {
        var decorator = new ExclamationDecorator(new Greeter());

        Assert.Equal("Hello, Ada!", decorator.Greet("Ada"));
    }

    /// <summary>
    /// Verifies that stacked decorators combine their behavior in the order in which they wrap each other.
    /// </summary>
    [Fact]
    public void Decorators_CombineBehavior_InOrderOfWrapping()
    {
        var greeter = new Greeter();
        IGreeter bracketsInside = new ExclamationDecorator(new BracketDecorator(greeter));
        IGreeter bracketsOutside = new BracketDecorator(new ExclamationDecorator(greeter));

        Assert.Equal("[Hello, Ada]!", bracketsInside.Greet("Ada"));
        Assert.Equal("[Hello, Ada!]", bracketsOutside.Greet("Ada"));
    }

    /// <summary>
    /// Verifies that the same kind of decorator can be applied more than once to a component.
    /// </summary>
    [Fact]
    public void Decorator_CanBeAppliedMoreThanOnce()
    {
        IGreeter greeter = new ExclamationDecorator(new ExclamationDecorator(new Greeter()));

        Assert.Equal("Hello, Ada!!", greeter.Greet("Ada"));
    }

    /// <summary>
    /// Verifies that client code written against the component interface works with a decorated component and with a
    /// plain one.
    /// </summary>
    [Fact]
    public void Decorator_StandsInForComponent_InClientCode()
    {
        IGreeter plain = new Greeter();
        IGreeter decorated = new BracketDecorator(new Greeter());

        Assert.Equal("Hello, Ada and Hello, Grace", Welcome(plain));
        Assert.Equal("[Hello, Ada] and [Hello, Grace]", Welcome(decorated));
    }

    /// <summary>
    /// Verifies that several decorators can wrap the same component without changing it or each other.
    /// </summary>
    [Fact]
    public void Decorators_OfSameComponent_AreIndependent()
    {
        var greeter = new Greeter();
        var exclaiming = new ExclamationDecorator(greeter);
        var bracketed = new BracketDecorator(greeter);

        Assert.Equal("Hello, Ada", greeter.Greet("Ada"));
        Assert.Equal("Hello, Ada!", exclaiming.Greet("Ada"));
        Assert.Equal("[Hello, Ada]", bracketed.Greet("Ada"));
    }

    /// <summary>
    /// Verifies that <see cref="Decorator{TComponent}.Unwrap"/> returns a component that is not a decorator as it is.
    /// </summary>
    [Fact]
    public void Unwrap_ReturnsSameComponent_WhenComponentIsNotDecorator()
    {
        var greeter = new Greeter();

        Assert.Same(greeter, Decorator<IGreeter>.Unwrap(greeter));
    }

    /// <summary>
    /// Verifies that <see cref="Decorator{TComponent}.Unwrap"/> returns the wrapped component of a single decorator,
    /// which is not identical to the decorator.
    /// </summary>
    [Fact]
    public void Unwrap_ReturnsWrappedComponent_ForSingleDecorator()
    {
        var greeter = new Greeter();
        IGreeter decorated = new ExclamationDecorator(greeter);

        var unwrapped = Decorator<IGreeter>.Unwrap(decorated);

        Assert.NotSame(decorated, greeter);
        Assert.Same(greeter, unwrapped);
    }

    /// <summary>
    /// Verifies that <see cref="Decorator{TComponent}.Unwrap"/> looks through every decorator of a stack.
    /// </summary>
    [Fact]
    public void Unwrap_ReturnsInnermostComponent_ForStackOfDecorators()
    {
        var greeter = new Greeter();
        IGreeter stack = new BracketDecorator(new ExclamationDecorator(new BracketDecorator(greeter)));

        Assert.Same(greeter, Decorator<IGreeter>.Unwrap(stack));
    }

    /// <summary>
    /// Verifies that <see cref="Decorator{TComponent}.Unwrap"/> also looks through decorators that implement
    /// <see cref="IDecorator{TComponent}"/> without deriving from <see cref="Decorator{TComponent}"/>.
    /// </summary>
    [Fact]
    public void Unwrap_LooksThroughDecorators_ThatOnlyImplementIDecorator()
    {
        var greeter = new Greeter();
        IGreeter stack = new ExclamationDecorator(new ManualDecorator(new BracketDecorator(greeter)));

        Assert.Same(greeter, Decorator<IGreeter>.Unwrap(stack));
    }

    /// <summary>
    /// Verifies that decorators of an abstract class, which cannot derive from <see cref="Decorator{TComponent}"/>,
    /// take part in unwrapping by implementing <see cref="IDecorator{TComponent}"/>.
    /// </summary>
    [Fact]
    public void Unwrap_LooksThroughDecorators_OfAbstractClassComponent()
    {
        var channel = new PlainChannel();
        Channel stack = new PrefixedChannel(new PrefixedChannel(channel));

        Assert.Same(channel, Decorator<Channel>.Unwrap(stack));
        Assert.Equal("> > hello", stack.Send("hello"));
    }

    /// <summary>
    /// Verifies that a stack can be inspected as a stack of a base type of its component type.
    /// </summary>
    [Fact]
    public void Unwrap_InspectsStack_AsStackOfBaseType()
    {
        var greeter = new Greeter();
        var stack = new ExclamationDecorator(new BracketDecorator(greeter));

        Assert.Same(greeter, Decorator<object>.Unwrap(stack));
    }

    /// <summary>
    /// Verifies that a null component is rejected by <see cref="Decorator{TComponent}.Unwrap"/>.
    /// </summary>
    [Fact]
    public void Unwrap_ThrowsArgumentNullException_WhenComponentIsNull()
    {
        Assert.Throws<ArgumentNullException>("component", () => Decorator<IGreeter>.Unwrap(null!));
    }

    /// <summary>
    /// Verifies that <see cref="Decorator{TComponent}.Unwrap"/> reports a decorator that returns a null component.
    /// </summary>
    [Fact]
    public void Unwrap_ThrowsInvalidOperationException_WhenDecoratorReturnsNullComponent()
    {
        IGreeter stack = new ExclamationDecorator(new NullComponentDecorator());

        var exception = Assert.Throws<InvalidOperationException>(() => Decorator<IGreeter>.Unwrap(stack));

        Assert.Contains(nameof(NullComponentDecorator), exception.Message);
    }

    /// <summary>
    /// Verifies that a component that is not a decorator is the only layer of its own stack.
    /// </summary>
    [Fact]
    public void GetLayers_ReturnsOnlyComponent_WhenComponentIsNotDecorator()
    {
        var greeter = new Greeter();

        var layers = Decorator<IGreeter>.GetLayers(greeter);

        Assert.Same(greeter, Assert.Single(layers));
    }

    /// <summary>
    /// Verifies that the layers are returned from the outermost decorator to the innermost component.
    /// </summary>
    [Fact]
    public void GetLayers_ReturnsLayers_FromOutermostToInnermost()
    {
        var greeter = new Greeter();
        var inner = new BracketDecorator(greeter);
        var middle = new ManualDecorator(inner);
        var outer = new ExclamationDecorator(middle);

        var layers = Decorator<IGreeter>.GetLayers(outer);

        Assert.Equal([outer, middle, inner, greeter], layers);
    }

    /// <summary>
    /// Verifies that the last layer is the component that <see cref="Decorator{TComponent}.Unwrap"/> returns.
    /// </summary>
    [Fact]
    public void GetLayers_EndsWithComponentReturnedByUnwrap()
    {
        IGreeter stack = new BracketDecorator(new ExclamationDecorator(new Greeter()));

        var layers = Decorator<IGreeter>.GetLayers(stack);

        Assert.Same(Decorator<IGreeter>.Unwrap(stack), layers[layers.Count - 1]);
        Assert.Same(stack, layers[0]);
    }

    /// <summary>
    /// Verifies that the returned layers cannot be modified.
    /// </summary>
    [Fact]
    public void GetLayers_ReturnsReadOnlyList()
    {
        var layers = Decorator<IGreeter>.GetLayers(new ExclamationDecorator(new Greeter()));

        var list = Assert.IsAssignableFrom<IList<IGreeter>>(layers);

        Assert.True(list.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => list.Add(new Greeter()));
    }

    /// <summary>
    /// Verifies that a null component is rejected by <see cref="Decorator{TComponent}.GetLayers"/> when the method is
    /// called, not when the result is enumerated.
    /// </summary>
    [Fact]
    public void GetLayers_ThrowsArgumentNullException_WhenComponentIsNull()
    {
        Assert.Throws<ArgumentNullException>("component", () => Decorator<IGreeter>.GetLayers(null!));
    }

    /// <summary>
    /// Verifies that <see cref="Decorator{TComponent}.GetLayers"/> reports a decorator that returns a null component.
    /// </summary>
    [Fact]
    public void GetLayers_ThrowsInvalidOperationException_WhenDecoratorReturnsNullComponent()
    {
        IGreeter stack = new ExclamationDecorator(new NullComponentDecorator());

        var exception = Assert.Throws<InvalidOperationException>(() => Decorator<IGreeter>.GetLayers(stack));

        Assert.Contains(nameof(NullComponentDecorator), exception.Message);
    }

    /// <summary>
    /// Verifies that a stack can be used and inspected from multiple threads at the same time.
    /// </summary>
    [Fact]
    public void Stack_BehavesConsistently_WhenUsedConcurrently()
    {
        const int callsPerThread = 100;
        var greeter = new Greeter();
        IGreeter stack = new ExclamationDecorator(new BracketDecorator(greeter));

        RunConcurrently(_ =>
        {
            for (var i = 0; i < callsPerThread; i++)
            {
                Assert.Equal("[Hello, Ada]!", stack.Greet("Ada"));
                Assert.Same(greeter, Decorator<IGreeter>.Unwrap(stack));
                Assert.Equal(3, Decorator<IGreeter>.GetLayers(stack).Count);
            }
        });
    }

    private static string Welcome(IGreeter greeter)
    {
        return $"{greeter.Greet("Ada")} and {greeter.Greet("Grace")}";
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

    private sealed class ExclamationDecorator : Decorator<IGreeter>, IGreeter
    {
        public ExclamationDecorator(IGreeter greeter) : base(greeter)
        {
        }

        public IGreeter Wrapped
        {
            get { return Component; }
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

    // Implements IDecorator<IGreeter> directly instead of deriving from Decorator<IGreeter>.
    private sealed class ManualDecorator : IGreeter, IDecorator<IGreeter>
    {
        public ManualDecorator(IGreeter component)
        {
            Component = component;
        }

        public IGreeter Component { get; }

        public string Greet(string name)
        {
            return Component.Greet(name);
        }
    }

    private sealed class NullComponentDecorator : IGreeter, IDecorator<IGreeter>
    {
        public IGreeter Component
        {
            get { return null!; }
        }

        public string Greet(string name)
        {
            return name;
        }
    }

    private abstract class Channel
    {
        public abstract string Send(string message);
    }

    private sealed class PlainChannel : Channel
    {
        public override string Send(string message)
        {
            return message;
        }
    }

    // A decorator of an abstract class has to derive from it, so it cannot derive from Decorator<Channel>.
    private sealed class PrefixedChannel : Channel, IDecorator<Channel>
    {
        public PrefixedChannel(Channel component)
        {
            Component = component;
        }

        public Channel Component { get; }

        public override string Send(string message)
        {
            return Component.Send($"> {message}");
        }
    }
}
