using DesignPatterns.Creational;

namespace DesignPatterns.Tests.Creational;

/// <summary>
/// Tests for <see cref="PrototypeRegistry{TKey,TPrototype}"/>.
/// </summary>
/// <remarks>
/// Every test creates its own registry, so the tests are independent of each other and of the test execution order.
/// </remarks>
public class PrototypeRegistryTests
{
    private const int ConcurrentThreadCount = 16;

    /// <summary>
    /// Verifies that creating by key returns a clone of the registered prototype rather than the prototype itself.
    /// </summary>
    [Fact]
    public void Create_ReturnsClone_OfRegisteredPrototype()
    {
        var registry = new PrototypeRegistry<string, Shape>();
        var prototype = new Circle("red", 5);
        registry.Register("circle", prototype);

        var clone = registry.Create("circle");

        var circle = Assert.IsType<Circle>(clone);
        Assert.NotSame(prototype, circle);
        Assert.Equal("red", circle.Color);
        Assert.Equal(5, circle.Radius);
    }

    /// <summary>
    /// Verifies that every call creates a distinct instance.
    /// </summary>
    [Fact]
    public void Create_ReturnsNewInstance_OnEveryCall()
    {
        var registry = new PrototypeRegistry<string, Shape>();
        registry.Register("circle", new Circle("red", 5));

        var first = registry.Create("circle");
        var second = registry.Create("circle");

        Assert.NotSame(first, second);
    }

    /// <summary>
    /// Verifies that modifying a clone affects neither the registered prototype nor the clones created afterwards.
    /// </summary>
    [Fact]
    public void Create_LeavesRegisteredPrototypeUnchanged_WhenCloneIsModified()
    {
        var registry = new PrototypeRegistry<string, Shape>();
        var prototype = new Circle("red", 5);
        registry.Register("circle", prototype);

        var clone = registry.Create("circle");
        clone.Color = "blue";

        Assert.Equal("red", prototype.Color);
        Assert.Equal("red", registry.Create("circle").Color);
    }

    /// <summary>
    /// Verifies that prototypes of different concrete types can be registered side by side and that each clone keeps
    /// the runtime type of its prototype.
    /// </summary>
    [Fact]
    public void Create_PreservesRuntimeType_OfEachRegisteredPrototype()
    {
        var registry = new PrototypeRegistry<string, Shape>();
        registry.Register("circle", new Circle("red", 5));
        registry.Register("square", new Square("blue", 7));

        var circle = Assert.IsType<Circle>(registry.Create("circle"));
        var square = Assert.IsType<Square>(registry.Create("square"));

        Assert.Equal(5, circle.Radius);
        Assert.Equal(7, square.Side);
    }

    /// <summary>
    /// Verifies that creating by a key that is not registered fails with a descriptive exception.
    /// </summary>
    [Fact]
    public void Create_ThrowsKeyNotFoundException_WhenKeyIsNotRegistered()
    {
        var registry = new PrototypeRegistry<string, Shape>();
        registry.Register("circle", new Circle("red", 5));

        var exception = Assert.Throws<KeyNotFoundException>(() => registry.Create("hexagon"));

        Assert.Contains("hexagon", exception.Message);
    }

    /// <summary>
    /// Verifies that a null key is rejected.
    /// </summary>
    [Fact]
    public void Create_ThrowsArgumentNullException_WhenKeyIsNull()
    {
        var registry = new PrototypeRegistry<string, Shape>();

        Assert.Throws<ArgumentNullException>("key", () => registry.Create(null!));
    }

    /// <summary>
    /// Verifies that trying to create by a registered key returns a clone of the registered prototype.
    /// </summary>
    [Fact]
    public void TryCreate_ReturnsTrueAndClone_WhenKeyIsRegistered()
    {
        var registry = new PrototypeRegistry<string, Shape>();
        var prototype = new Circle("red", 5);
        registry.Register("circle", prototype);

        var found = registry.TryCreate("circle", out var clone);

        Assert.True(found);
        var circle = Assert.IsType<Circle>(clone);
        Assert.NotSame(prototype, circle);
        Assert.Equal(5, circle.Radius);
    }

    /// <summary>
    /// Verifies that trying to create by a key that is not registered reports the failure instead of throwing.
    /// </summary>
    [Fact]
    public void TryCreate_ReturnsFalseAndNull_WhenKeyIsNotRegistered()
    {
        var registry = new PrototypeRegistry<string, Shape>();

        var found = registry.TryCreate("hexagon", out var clone);

        Assert.False(found);
        Assert.Null(clone);
    }

    /// <summary>
    /// Verifies that a null key is rejected.
    /// </summary>
    [Fact]
    public void TryCreate_ThrowsArgumentNullException_WhenKeyIsNull()
    {
        var registry = new PrototypeRegistry<string, Shape>();

        Assert.Throws<ArgumentNullException>("key", () => registry.TryCreate(null!, out _));
    }

    /// <summary>
    /// Verifies that registering under a key that is already in use replaces the previous prototype.
    /// </summary>
    [Fact]
    public void Register_ReplacesPrototype_WhenKeyIsAlreadyRegistered()
    {
        var registry = new PrototypeRegistry<string, Shape>();
        registry.Register("shape", new Circle("red", 5));

        registry.Register("shape", new Square("blue", 7));

        var square = Assert.IsType<Square>(registry.Create("shape"));
        Assert.Equal(7, square.Side);
        Assert.Equal(1, registry.Count);
    }

    /// <summary>
    /// Verifies that the prototype is stored as given, so that a configured instance is cloned as it was configured.
    /// </summary>
    [Fact]
    public void Register_KeepsPrototypeConfiguration_ForLaterClones()
    {
        var registry = new PrototypeRegistry<string, Shape>();
        registry.Register("red-circle", new Circle("red", 5));
        registry.Register("blue-circle", new Circle("blue", 9));

        var red = Assert.IsType<Circle>(registry.Create("red-circle"));
        var blue = Assert.IsType<Circle>(registry.Create("blue-circle"));

        Assert.Equal(("red", 5), (red.Color, red.Radius));
        Assert.Equal(("blue", 9), (blue.Color, blue.Radius));
    }

    /// <summary>
    /// Verifies that a null key is rejected.
    /// </summary>
    [Fact]
    public void Register_ThrowsArgumentNullException_WhenKeyIsNull()
    {
        var registry = new PrototypeRegistry<string, Shape>();

        Assert.Throws<ArgumentNullException>("key", () => registry.Register(null!, new Circle("red", 5)));
    }

    /// <summary>
    /// Verifies that a null prototype is rejected and does not leave a registration behind.
    /// </summary>
    [Fact]
    public void Register_ThrowsArgumentNullException_WhenPrototypeIsNull()
    {
        var registry = new PrototypeRegistry<string, Shape>();

        Assert.Throws<ArgumentNullException>("prototype", () => registry.Register("circle", null!));

        Assert.False(registry.IsRegistered("circle"));
    }

    /// <summary>
    /// Verifies that a removed prototype can no longer be cloned.
    /// </summary>
    [Fact]
    public void Unregister_RemovesPrototype_WhenKeyIsRegistered()
    {
        var registry = new PrototypeRegistry<string, Shape>();
        registry.Register("circle", new Circle("red", 5));
        registry.Register("square", new Square("blue", 7));

        var removed = registry.Unregister("circle");

        Assert.True(removed);
        Assert.False(registry.IsRegistered("circle"));
        Assert.Throws<KeyNotFoundException>(() => registry.Create("circle"));
        Assert.True(registry.IsRegistered("square"));
    }

    /// <summary>
    /// Verifies that removing a key that is not registered is reported rather than treated as an error.
    /// </summary>
    [Fact]
    public void Unregister_ReturnsFalse_WhenKeyIsNotRegistered()
    {
        var registry = new PrototypeRegistry<string, Shape>();

        Assert.False(registry.Unregister("circle"));
    }

    /// <summary>
    /// Verifies that a null key is rejected.
    /// </summary>
    [Fact]
    public void Unregister_ThrowsArgumentNullException_WhenKeyIsNull()
    {
        var registry = new PrototypeRegistry<string, Shape>();

        Assert.Throws<ArgumentNullException>("key", () => registry.Unregister(null!));
    }

    /// <summary>
    /// Verifies that a key is reported as registered exactly while a prototype is registered under it.
    /// </summary>
    [Fact]
    public void IsRegistered_ReflectsRegistrations()
    {
        var registry = new PrototypeRegistry<string, Shape>();
        Assert.False(registry.IsRegistered("circle"));

        registry.Register("circle", new Circle("red", 5));
        Assert.True(registry.IsRegistered("circle"));

        registry.Unregister("circle");
        Assert.False(registry.IsRegistered("circle"));
    }

    /// <summary>
    /// Verifies that a null key is rejected.
    /// </summary>
    [Fact]
    public void IsRegistered_ThrowsArgumentNullException_WhenKeyIsNull()
    {
        var registry = new PrototypeRegistry<string, Shape>();

        Assert.Throws<ArgumentNullException>("key", () => registry.IsRegistered(null!));
    }

    /// <summary>
    /// Verifies that the count follows registrations, replacements and removals.
    /// </summary>
    [Fact]
    public void Count_ReflectsNumberOfRegisteredPrototypes()
    {
        var registry = new PrototypeRegistry<string, Shape>();
        Assert.Equal(0, registry.Count);

        registry.Register("circle", new Circle("red", 5));
        registry.Register("square", new Square("blue", 7));
        Assert.Equal(2, registry.Count);

        registry.Register("circle", new Circle("green", 3));
        Assert.Equal(2, registry.Count);

        registry.Unregister("square");
        Assert.Equal(1, registry.Count);
    }

    /// <summary>
    /// Verifies that prototypes that implement <see cref="IPrototype{T}"/> themselves, without deriving from
    /// <see cref="Prototype{T}"/>, can be registered as well.
    /// </summary>
    [Fact]
    public void Create_ClonesCustomPrototypeImplementation()
    {
        var registry = new PrototypeRegistry<string, Weapon>();
        var prototype = new Weapon("sword", 12);
        registry.Register("sword", prototype);

        var clone = registry.Create("sword");

        Assert.NotSame(prototype, clone);
        Assert.Equal("sword", clone.Name);
        Assert.Equal(12, clone.Damage);
    }

    /// <summary>
    /// Verifies that keys are not limited to strings.
    /// </summary>
    [Fact]
    public void Create_SupportsNonStringKeys()
    {
        var registry = new PrototypeRegistry<ShapeKind, Shape>();
        registry.Register(ShapeKind.Circle, new Circle("red", 5));
        registry.Register(ShapeKind.Square, new Square("blue", 7));

        Assert.IsType<Circle>(registry.Create(ShapeKind.Circle));
        Assert.IsType<Square>(registry.Create(ShapeKind.Square));
    }

    /// <summary>
    /// Verifies that concurrent requests for the same key each receive their own fully copied instance.
    /// </summary>
    [Fact]
    public void Create_ReturnsDistinctClones_WhenCalledConcurrently()
    {
        var registry = new PrototypeRegistry<string, Shape>();
        var prototype = new Circle("red", 5);
        registry.Register("circle", prototype);
        var clones = new Shape[ConcurrentThreadCount];

        RunConcurrently(index => clones[index] = registry.Create("circle"));

        Assert.All(clones, clone =>
        {
            var circle = Assert.IsType<Circle>(clone);
            Assert.NotSame(prototype, circle);
            Assert.Equal("red", circle.Color);
            Assert.Equal(5, circle.Radius);
        });
        Assert.Equal(ConcurrentThreadCount, clones.Distinct().Count());
    }

    /// <summary>
    /// Verifies that concurrent registrations under distinct keys are all retained.
    /// </summary>
    [Fact]
    public void Register_KeepsEveryPrototype_WhenCalledConcurrentlyWithDistinctKeys()
    {
        var registry = new PrototypeRegistry<int, Shape>();

        RunConcurrently(index => registry.Register(index, new Circle("red", index)));

        Assert.Equal(ConcurrentThreadCount, registry.Count);
        for (var index = 0; index < ConcurrentThreadCount; index++)
        {
            var circle = Assert.IsType<Circle>(registry.Create(index));
            Assert.Equal(index, circle.Radius);
        }
    }

    /// <summary>
    /// Verifies that replacing a prototype is atomic: while some threads keep replacing the prototype registered under
    /// a key, other threads always find a prototype to clone.
    /// </summary>
    [Fact]
    public void Create_AlwaysFindsPrototype_WhileItIsBeingReplaced()
    {
        const int iterations = 200;
        var registry = new PrototypeRegistry<string, Shape>();
        registry.Register("shape", new Circle("red", 0));

        RunConcurrently(index =>
        {
            for (var i = 0; i < iterations; i++)
            {
                if (index % 2 == 0)
                {
                    registry.Register("shape", new Circle("red", i));
                }
                else
                {
                    Assert.IsType<Circle>(registry.Create("shape"));
                }
            }
        });

        Assert.Equal(1, registry.Count);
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

    private enum ShapeKind
    {
        Circle,
        Square
    }

    private abstract class Shape : Prototype<Shape>
    {
        protected Shape(string color)
        {
            Color = color;
        }

        public string Color { get; set; }
    }

    private sealed class Circle : Shape
    {
        public Circle(string color, int radius) : base(color)
        {
            Radius = radius;
        }

        public int Radius { get; }
    }

    private sealed class Square : Shape
    {
        public Square(string color, int side) : base(color)
        {
            Side = side;
        }

        public int Side { get; }
    }

    private sealed class Weapon : IPrototype<Weapon>
    {
        public Weapon(string name, int damage)
        {
            Name = name;
            Damage = damage;
        }

        private Weapon(Weapon source) : this(source.Name, source.Damage)
        {
        }

        public string Name { get; }

        public int Damage { get; }

        public Weapon Clone()
        {
            return new Weapon(this);
        }
    }
}
