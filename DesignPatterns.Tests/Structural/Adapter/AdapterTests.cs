using System.Reflection;
using DesignPatterns.Structural;

namespace DesignPatterns.Tests.Structural;

/// <summary>
/// Tests for <see cref="Adapter{TAdaptee}"/>.
/// </summary>
/// <remarks>
/// Every test creates its own adaptee and adapter, so the tests are independent of each other and of the test
/// execution order.
/// </remarks>
public class AdapterTests
{
    private const int ConcurrentThreadCount = 16;

    /// <summary>
    /// Verifies that a null adaptee is rejected.
    /// </summary>
    [Fact]
    public void Constructor_ThrowsArgumentNullException_WhenAdapteeIsNull()
    {
        Assert.Throws<ArgumentNullException>("adaptee", () => new ThermometerAdapter(null!));
    }

    /// <summary>
    /// Verifies that the adapter wraps the adaptee it was given rather than a copy of it.
    /// </summary>
    [Fact]
    public void Adaptee_ReturnsWrappedInstance_WithoutCopyingIt()
    {
        var thermometer = new FahrenheitThermometer(212);

        var adapter = new ThermometerAdapter(thermometer);

        Assert.Same(thermometer, adapter.WrappedThermometer);
    }

    /// <summary>
    /// Verifies that the adaptee is exposed to derived classes only, so that the clients of an adapter see nothing but
    /// the target interface.
    /// </summary>
    [Fact]
    public void Adaptee_IsAccessibleOnlyToDerivedClasses()
    {
        var getter = typeof(Adapter<FahrenheitThermometer>)
            .GetProperty("Adaptee", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            ?.GetMethod;

        Assert.NotNull(getter);
        Assert.True(getter.IsFamily);
    }

    /// <summary>
    /// Verifies that a derived adapter translates the calls of the target interface into calls of the adaptee.
    /// </summary>
    [Fact]
    public void ReadCelsius_ConvertsReadingOfAdaptee()
    {
        Assert.Equal(0, new ThermometerAdapter(new FahrenheitThermometer(32)).ReadCelsius(), precision: 6);
        Assert.Equal(100, new ThermometerAdapter(new FahrenheitThermometer(212)).ReadCelsius(), precision: 6);
        Assert.Equal(-40, new ThermometerAdapter(new FahrenheitThermometer(-40)).ReadCelsius(), precision: 6);
    }

    /// <summary>
    /// Verifies that the adapter always delegates to the current state of the adaptee, because it holds a reference
    /// rather than a snapshot.
    /// </summary>
    [Fact]
    public void ReadCelsius_ReflectsChangesOfAdaptee()
    {
        var thermometer = new FahrenheitThermometer(32);
        var sensor = new ThermometerAdapter(thermometer);
        Assert.Equal(0, sensor.ReadCelsius(), precision: 6);

        thermometer.Fahrenheit = 212;

        Assert.Equal(100, sensor.ReadCelsius(), precision: 6);
    }

    /// <summary>
    /// Verifies that several adapters can wrap the same adaptee and that all of them observe its state.
    /// </summary>
    [Fact]
    public void Constructor_AllowsSeveralAdapters_ForTheSameAdaptee()
    {
        var thermometer = new FahrenheitThermometer(32);
        var first = new ThermometerAdapter(thermometer);
        var second = new ThermometerAdapter(thermometer);

        thermometer.Fahrenheit = 212;

        Assert.NotSame(first, second);
        Assert.Same(first.WrappedThermometer, second.WrappedThermometer);
        Assert.Equal(100, first.ReadCelsius(), precision: 6);
        Assert.Equal(100, second.ReadCelsius(), precision: 6);
    }

    /// <summary>
    /// Verifies that a client that depends on the target interface works with adapted and native implementations
    /// alike, without knowing which of them it uses.
    /// </summary>
    [Fact]
    public void Client_TreatsAdaptedAndNativeSensorsUniformly()
    {
        ITemperatureSensor[] sensors =
        [
            new CelsiusSensor(20),
            new ThermometerAdapter(new FahrenheitThermometer(50)),
            new ThermometerAdapter(new FahrenheitThermometer(86))
        ];

        var average = sensors.Average(sensor => sensor.ReadCelsius());

        Assert.Equal(20, average, precision: 6);
    }

    /// <summary>
    /// Verifies that the adaptee type can be an interface, so that one adapter serves every implementation of it.
    /// </summary>
    [Fact]
    public void Constructor_AcceptsAnyImplementation_WhenAdapteeTypeIsInterface()
    {
        var fromThermometer = new FahrenheitSourceAdapter(new FahrenheitThermometer(212));
        var fromConstant = new FahrenheitSourceAdapter(new ConstantFahrenheitSource(32));

        Assert.Equal(100, fromThermometer.ReadCelsius(), precision: 6);
        Assert.Equal(0, fromConstant.ReadCelsius(), precision: 6);
    }

    /// <summary>
    /// Verifies that the base class itself holds no mutable state: an adapter whose adaptee is thread-safe can be
    /// shared between threads.
    /// </summary>
    [Fact]
    public void Adapter_CanBeSharedBetweenThreads_WhenAdapteeIsThreadSafe()
    {
        const int callsPerThread = 100;
        var generator = new IdGeneratorAdapter(new LegacySequence());
        var ids = new int[ConcurrentThreadCount][];

        RunConcurrently(index =>
        {
            ids[index] = new int[callsPerThread];
            for (var i = 0; i < callsPerThread; i++)
            {
                ids[index][i] = generator.NextId();
            }
        });

        var allIds = ids.SelectMany(threadIds => threadIds).ToArray();
        Assert.Equal(ConcurrentThreadCount * callsPerThread, allIds.Distinct().Count());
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

    private interface ITemperatureSensor
    {
        double ReadCelsius();
    }

    private interface IFahrenheitSource
    {
        double Fahrenheit { get; }
    }

    private interface IIdGenerator
    {
        int NextId();
    }

    private sealed class CelsiusSensor : ITemperatureSensor
    {
        private readonly double _celsius;

        public CelsiusSensor(double celsius)
        {
            _celsius = celsius;
        }

        public double ReadCelsius()
        {
            return _celsius;
        }
    }

    private sealed class FahrenheitThermometer : IFahrenheitSource
    {
        public FahrenheitThermometer(double fahrenheit)
        {
            Fahrenheit = fahrenheit;
        }

        public double Fahrenheit { get; set; }
    }

    private sealed class ConstantFahrenheitSource : IFahrenheitSource
    {
        public ConstantFahrenheitSource(double fahrenheit)
        {
            Fahrenheit = fahrenheit;
        }

        public double Fahrenheit { get; }
    }

    private sealed class LegacySequence
    {
        private int _last;

        public int Advance()
        {
            return Interlocked.Increment(ref _last);
        }
    }

    private sealed class ThermometerAdapter : Adapter<FahrenheitThermometer>, ITemperatureSensor
    {
        public ThermometerAdapter(FahrenheitThermometer thermometer) : base(thermometer)
        {
        }

        public FahrenheitThermometer WrappedThermometer
        {
            get { return Adaptee; }
        }

        public double ReadCelsius()
        {
            return (Adaptee.Fahrenheit - 32) * 5 / 9;
        }
    }

    private sealed class FahrenheitSourceAdapter : Adapter<IFahrenheitSource>, ITemperatureSensor
    {
        public FahrenheitSourceAdapter(IFahrenheitSource source) : base(source)
        {
        }

        public double ReadCelsius()
        {
            return (Adaptee.Fahrenheit - 32) * 5 / 9;
        }
    }

    private sealed class IdGeneratorAdapter : Adapter<LegacySequence>, IIdGenerator
    {
        public IdGeneratorAdapter(LegacySequence sequence) : base(sequence)
        {
        }

        public int NextId()
        {
            return Adaptee.Advance();
        }
    }
}
