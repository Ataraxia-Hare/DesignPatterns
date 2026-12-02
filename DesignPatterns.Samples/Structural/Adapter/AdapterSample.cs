using DesignPatterns.Structural;

namespace DesignPatterns.Samples.Structural;

public static class AdapterSample
{
    public static void Run()
    {
        var thermostat = new Thermostat(targetCelsius: 20);

        var livingRoomSensor = new DigitalSensor(celsius: 21.5);

        // The old thermometer cannot be changed, so an adapter makes it look like an ITemperatureSensor.
        var garageThermometer = new FahrenheitThermometer(fahrenheit: 59);
        var garageSensor = new FahrenheitThermometerAdapter(garageThermometer);

        Console.WriteLine("-- Use native and adapted sensors alike --");
        thermostat.Control("living room", livingRoomSensor);
        thermostat.Control("garage", garageSensor);

        Console.WriteLine("-- Follow the adaptee --");
        garageThermometer.Update(77);
        thermostat.Control("garage", garageSensor);

        Console.WriteLine("-- Convert errors --");
        garageThermometer.Update(FahrenheitThermometer.NoReading);
        try
        {
            thermostat.Control("garage", garageSensor);
        }
        catch (InvalidOperationException exception)
        {
            Console.WriteLine($"Caught: {exception.Message}");
        }
    }

    // The target: the only interface the thermostat knows.
    private interface ITemperatureSensor
    {
        double ReadCelsius();
    }

    private sealed class Thermostat
    {
        private readonly double _targetCelsius;

        public Thermostat(double targetCelsius)
        {
            _targetCelsius = targetCelsius;
        }

        // The thermostat cannot tell whether it reads a native sensor or an adapted one.
        public void Control(string room, ITemperatureSensor sensor)
        {
            var celsius = sensor.ReadCelsius();
            var action = celsius < _targetCelsius ? "on" : "off";

            Console.WriteLine(FormattableString.Invariant($"{room}: {celsius:F1} C, heating {action}"));
        }
    }

    private sealed class DigitalSensor : ITemperatureSensor
    {
        private readonly double _celsius;

        public DigitalSensor(double celsius)
        {
            _celsius = celsius;
        }

        public double ReadCelsius()
        {
            return _celsius;
        }
    }

    // The adaptee: a class of an old library. It reports Fahrenheit and signals a failure with a special value.
    private sealed class FahrenheitThermometer
    {
        public const double NoReading = -999;

        private double _fahrenheit;

        public FahrenheitThermometer(double fahrenheit)
        {
            _fahrenheit = fahrenheit;
        }

        public double ReadFahrenheit()
        {
            return _fahrenheit;
        }

        public void Update(double fahrenheit)
        {
            _fahrenheit = fahrenheit;
        }
    }

    private sealed class FahrenheitThermometerAdapter : Adapter<FahrenheitThermometer>, ITemperatureSensor
    {
        public FahrenheitThermometerAdapter(FahrenheitThermometer thermometer) : base(thermometer)
        {
        }

        public double ReadCelsius()
        {
            var fahrenheit = Adaptee.ReadFahrenheit();

            // The target interface reports a missing reading with an exception instead of a special value.
            if (fahrenheit == FahrenheitThermometer.NoReading)
            {
                throw new InvalidOperationException("The thermometer has no reading.");
            }

            return (fahrenheit - 32) * 5 / 9;
        }
    }
}
