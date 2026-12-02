using DesignPatterns.Behavioral;

namespace DesignPatterns.Samples.Behavioral;

public static class ObserverSample
{
    public static void Run()
    {
        var station = new WeatherStation();
        ISubject<TemperatureReading> subscriptions = station;
        var display = new TemperatureDisplay();
        var statistics = new TemperatureStatistics();

        Console.WriteLine("-- Observe weather station changes --");
        subscriptions.Attach(display);
        subscriptions.Attach(statistics);
        Console.WriteLine($"Observers: {subscriptions.ObserverCount}");
        station.SetTemperature(20m);
        station.SetTemperature(22m);

        Console.WriteLine("-- Detach the display --");
        subscriptions.Detach(display);
        Console.WriteLine($"Observers: {subscriptions.ObserverCount}");
        station.SetTemperature(24m);

        Console.WriteLine("-- Reattach without replaying prior readings --");
        subscriptions.Attach(display);
        Console.WriteLine($"Observers: {subscriptions.ObserverCount}");
        station.SetTemperature(26m);

        Console.WriteLine("-- Detach all observers --");
        subscriptions.Detach(display);
        subscriptions.Detach(statistics);
        station.SetTemperature(28m);
        Console.WriteLine(FormattableString.Invariant(
            $"Observers: {subscriptions.ObserverCount}; station temperature: {station.Reading!.Celsius:0.0} C"));
    }

    private sealed class TemperatureReading
    {
        public TemperatureReading(decimal celsius)
        {
            Celsius = celsius;
        }

        public decimal Celsius { get; }
    }

    private sealed class WeatherStation : Subject<TemperatureReading>
    {
        public TemperatureReading? Reading { get; private set; }

        public void SetTemperature(decimal celsius)
        {
            if (celsius < -273.15m)
            {
                throw new ArgumentOutOfRangeException(nameof(celsius), "Temperature cannot be below absolute zero.");
            }

            Reading = new TemperatureReading(celsius);
            Notify(Reading);
        }
    }

    private sealed class TemperatureDisplay : DesignPatterns.Behavioral.IObserver<TemperatureReading>
    {
        public void Update(TemperatureReading notification)
        {
            var reading = notification ?? throw new ArgumentNullException(nameof(notification));
            Console.WriteLine(FormattableString.Invariant($"[Display] temperature: {reading.Celsius:0.0} C"));
        }
    }

    private sealed class TemperatureStatistics : DesignPatterns.Behavioral.IObserver<TemperatureReading>
    {
        private decimal _total;
        private int _count;

        public void Update(TemperatureReading notification)
        {
            var reading = notification ?? throw new ArgumentNullException(nameof(notification));
            _total += reading.Celsius;
            _count++;
            Console.WriteLine(FormattableString.Invariant(
                $"[Statistics] readings: {_count}, average: {_total / _count:0.0} C"));
        }
    }
}
