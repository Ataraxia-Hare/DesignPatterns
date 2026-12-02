using DesignPatterns.Creational;

namespace DesignPatterns.Tests.Creational;

/// <summary>
/// Tests for <see cref="Prototype{T}"/>.
/// </summary>
/// <remarks>
/// Tests that observe constructor or hook invocations through static counters use their own dedicated prototype types
/// to remain independent of the test execution order.
/// </remarks>
public class PrototypeTests
{
    private const int ConcurrentThreadCount = 16;

    /// <summary>
    /// Verifies that cloning returns a new instance of the same type whose state is copied from the original.
    /// </summary>
    [Fact]
    public void Clone_ReturnsNewInstance_WithCopiedState()
    {
        var original = new Point(3, 4, "origin");

        var clone = original.Clone();

        Assert.NotSame(original, clone);
        Assert.Equal(3, clone.X);
        Assert.Equal(4, clone.Y);
        Assert.Equal("origin", clone.Label);
    }

    /// <summary>
    /// Verifies that every call creates a distinct instance and that the original is never returned.
    /// </summary>
    [Fact]
    public void Clone_ReturnsDistinctInstance_OnEveryCall()
    {
        var original = new Point(1, 2, "point");

        var first = original.Clone();
        var second = original.Clone();

        Assert.NotSame(first, second);
        Assert.NotSame(original, first);
        Assert.NotSame(original, second);
    }

    /// <summary>
    /// Verifies that changing a clone does not affect the original when the changed members hold values rather than
    /// references to shared objects.
    /// </summary>
    [Fact]
    public void Clone_ProducesIndependentCopy_ForValueMembers()
    {
        var original = new Point(1, 2, "point");
        var clone = original.Clone();

        clone.X = 10;
        clone.Label = "moved";

        Assert.Equal(1, original.X);
        Assert.Equal("point", original.Label);
        Assert.Equal(10, clone.X);
        Assert.Equal("moved", clone.Label);
    }

    /// <summary>
    /// Verifies that cloning through the root type of a hierarchy preserves the runtime type of the original and
    /// copies both the inherited and the declared state, including read-only members.
    /// </summary>
    [Fact]
    public void Clone_PreservesRuntimeType_AndCopiesInheritedAndDeclaredState()
    {
        Shape original = new Circle("c-1", "red", 5);

        var clone = original.Clone();

        var circle = Assert.IsType<Circle>(clone);
        Assert.NotSame(original, circle);
        Assert.Equal("c-1", circle.Id);
        Assert.Equal("red", circle.Color);
        Assert.Equal(5, circle.Radius);
    }

    /// <summary>
    /// Verifies that objects can be cloned polymorphically, without knowing their concrete types.
    /// </summary>
    [Fact]
    public void Clone_CopiesEachConcreteType_WhenCloningThroughRootType()
    {
        Shape[] originals = [new Circle("c-1", "red", 5), new Square("s-1", "blue", 7)];

        var clones = originals.Select(shape => shape.Clone()).ToArray();

        var circle = Assert.IsType<Circle>(clones[0]);
        var square = Assert.IsType<Square>(clones[1]);
        Assert.Equal(5, circle.Radius);
        Assert.Equal("red", circle.Color);
        Assert.Equal(7, square.Side);
        Assert.Equal("blue", square.Color);
    }

    /// <summary>
    /// Verifies that the constructor of the type is not invoked when cloning.
    /// </summary>
    [Fact]
    public void Clone_DoesNotInvokeConstructor()
    {
        var original = new ConstructorCountingPrototype();

        for (var i = 0; i < 3; i++)
        {
            _ = original.Clone();
        }

        Assert.Equal(1, ConstructorCountingPrototype.ConstructorCalls);
    }

    /// <summary>
    /// Verifies that cloning creates a shallow copy by default: reference-type members of the clone refer to the same
    /// objects as those of the original.
    /// </summary>
    [Fact]
    public void Clone_CreatesShallowCopy_ByDefault()
    {
        var original = new ShallowDocument("report", ["draft"]);

        var clone = original.Clone();
        clone.Tags.Add("reviewed");

        Assert.Same(original.Tags, clone.Tags);
        Assert.Contains("reviewed", original.Tags);
    }

    /// <summary>
    /// Verifies that <c>OnCloned</c> can deep copy reference-type members, so that the clone no longer shares them with
    /// the original.
    /// </summary>
    [Fact]
    public void OnCloned_CanDeepCopyMembers_SoTheCloneDoesNotShareThem()
    {
        var original = new DeepDocument("report", ["draft"]);

        var clone = original.Clone();
        clone.Tags.Add("reviewed");

        Assert.NotSame(original.Tags, clone.Tags);
        Assert.Equal(new[] { "draft" }, original.Tags);
        Assert.Equal(new[] { "draft", "reviewed" }, clone.Tags);
    }

    /// <summary>
    /// Verifies that <c>OnCloned</c> can reset state that must not be shared between the original and its clones.
    /// </summary>
    [Fact]
    public void OnCloned_CanResetState_ThatMustNotBeShared()
    {
        var original = new Ticket("concert");

        var clone = original.Clone();

        Assert.Equal("concert", clone.Event);
        Assert.NotEqual(original.Id, clone.Id);
    }

    /// <summary>
    /// Verifies that <c>OnCloned</c> runs on the clone, receives the instance being cloned as its source and is never
    /// invoked on the original.
    /// </summary>
    [Fact]
    public void OnCloned_RunsOnClone_WithClonedInstanceAsSource()
    {
        var original = new SourceRecordingPrototype();

        var clone = original.Clone();
        var cloneOfClone = clone.Clone();

        Assert.Null(original.Source);
        Assert.Same(original, clone.Source);
        Assert.Same(clone, cloneOfClone.Source);
    }

    /// <summary>
    /// Verifies that the fields of the clone have already been copied from the original when <c>OnCloned</c> runs.
    /// </summary>
    [Fact]
    public void OnCloned_ObservesCopiedState_BeforeCloneIsReturned()
    {
        var original = new StateObservingPrototype { Value = 42 };

        var clone = original.Clone();

        Assert.Null(original.ValueSeenByOnCloned);
        Assert.Equal(42, clone.ValueSeenByOnCloned);
    }

    /// <summary>
    /// Verifies that <c>OnCloned</c> is invoked exactly once per clone and not when the prototype is constructed.
    /// </summary>
    [Fact]
    public void OnCloned_IsInvokedOncePerClone()
    {
        var original = new OnClonedCountingPrototype();
        Assert.Equal(0, OnClonedCountingPrototype.OnClonedCalls);

        for (var i = 0; i < 3; i++)
        {
            _ = original.Clone();
        }

        Assert.Equal(3, OnClonedCountingPrototype.OnClonedCalls);
    }

    /// <summary>
    /// Verifies that a failure in <c>OnCloned</c> surfaces to the caller without affecting the original, so that
    /// cloning can be attempted again.
    /// </summary>
    [Fact]
    public void Clone_PropagatesFailure_WhenOnClonedFails()
    {
        var original = new FlakyPrototype { Value = 7 };

        Assert.Throws<InvalidOperationException>(() => original.Clone());

        var clone = original.Clone();

        Assert.NotSame(original, clone);
        Assert.Equal(7, original.Value);
        Assert.Equal(7, clone.Value);
        Assert.Equal(2, FlakyPrototype.OnClonedCalls);
    }

    /// <summary>
    /// Verifies that a prototype can be used through the covariant <see cref="IPrototype{T}"/> interface.
    /// </summary>
    [Fact]
    public void Clone_IsAvailable_ThroughCovariantInterface()
    {
        IPrototype<Shape> typed = new Circle("c-1", "red", 5);
        IPrototype<object> untyped = typed;

        var clone = untyped.Clone();

        var circle = Assert.IsType<Circle>(clone);
        Assert.NotSame(typed, circle);
        Assert.Equal(5, circle.Radius);
    }

    /// <summary>
    /// Verifies that the same prototype can be cloned from multiple threads at the same time, with every thread
    /// receiving its own fully copied instance.
    /// </summary>
    [Fact]
    public void Clone_ReturnsDistinctCopies_WhenCalledConcurrently()
    {
        var original = new DeepDocument("report", ["draft", "reviewed"]);
        var clones = new DeepDocument[ConcurrentThreadCount];

        RunConcurrently(index => clones[index] = original.Clone());

        Assert.All(clones, clone =>
        {
            Assert.NotSame(original, clone);
            Assert.NotSame(original.Tags, clone.Tags);
            Assert.Equal(original.Tags, clone.Tags);
        });
        Assert.Equal(ConcurrentThreadCount, clones.Distinct().Count());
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

    private sealed class Point : Prototype<Point>
    {
        public Point(int x, int y, string label)
        {
            X = x;
            Y = y;
            Label = label;
        }

        public int X { get; set; }

        public int Y { get; set; }

        public string Label { get; set; }
    }

    private abstract class Shape : Prototype<Shape>
    {
        protected Shape(string id, string color)
        {
            Id = id;
            Color = color;
        }

        public string Id { get; }

        public string Color { get; set; }
    }

    private sealed class Circle : Shape
    {
        public Circle(string id, string color, int radius) : base(id, color)
        {
            Radius = radius;
        }

        public int Radius { get; set; }
    }

    private sealed class Square : Shape
    {
        public Square(string id, string color, int side) : base(id, color)
        {
            Side = side;
        }

        public int Side { get; set; }
    }

    private sealed class ConstructorCountingPrototype : Prototype<ConstructorCountingPrototype>
    {
        private static int _constructorCalls;

        public ConstructorCountingPrototype()
        {
            Interlocked.Increment(ref _constructorCalls);
        }

        public static int ConstructorCalls
        {
            get { return Volatile.Read(ref _constructorCalls); }
        }
    }

    private sealed class ShallowDocument : Prototype<ShallowDocument>
    {
        public ShallowDocument(string title, List<string> tags)
        {
            Title = title;
            Tags = tags;
        }

        public string Title { get; set; }

        public List<string> Tags { get; }
    }

    private sealed class DeepDocument : Prototype<DeepDocument>
    {
        public DeepDocument(string title, List<string> tags)
        {
            Title = title;
            Tags = tags;
        }

        public string Title { get; set; }

        public List<string> Tags { get; private set; }

        protected override void OnCloned(DeepDocument source)
        {
            Tags = new List<string>(source.Tags);
        }
    }

    private sealed class Ticket : Prototype<Ticket>
    {
        public Ticket(string @event)
        {
            Event = @event;
        }

        public string Event { get; }

        public Guid Id { get; private set; } = Guid.NewGuid();

        protected override void OnCloned(Ticket source)
        {
            Id = Guid.NewGuid();
        }
    }

    private sealed class SourceRecordingPrototype : Prototype<SourceRecordingPrototype>
    {
        public SourceRecordingPrototype? Source { get; private set; }

        protected override void OnCloned(SourceRecordingPrototype source)
        {
            Source = source;
        }
    }

    private sealed class StateObservingPrototype : Prototype<StateObservingPrototype>
    {
        public int Value { get; set; }

        public int? ValueSeenByOnCloned { get; private set; }

        protected override void OnCloned(StateObservingPrototype source)
        {
            ValueSeenByOnCloned = Value;
        }
    }

    private sealed class OnClonedCountingPrototype : Prototype<OnClonedCountingPrototype>
    {
        private static int _onClonedCalls;

        public static int OnClonedCalls
        {
            get { return Volatile.Read(ref _onClonedCalls); }
        }

        protected override void OnCloned(OnClonedCountingPrototype source)
        {
            Interlocked.Increment(ref _onClonedCalls);
        }
    }

    private sealed class FlakyPrototype : Prototype<FlakyPrototype>
    {
        private static int _onClonedCalls;

        public static int OnClonedCalls
        {
            get { return Volatile.Read(ref _onClonedCalls); }
        }

        public int Value { get; set; }

        protected override void OnCloned(FlakyPrototype source)
        {
            if (Interlocked.Increment(ref _onClonedCalls) == 1)
            {
                throw new InvalidOperationException("Simulated failure while copying the prototype.");
            }
        }
    }
}
