using DesignPatterns.Behavioral;

namespace DesignPatterns.Samples.Behavioral;

public static class StrategySample
{
    public static void Run()
    {
        var parcel = new Parcel(2m);
        var standard = new StandardShippingStrategy();
        var context = new StrategyContext<Parcel, decimal>(standard);

        Console.WriteLine("-- Choose a shipping algorithm --");
        Console.WriteLine(FormattableString.Invariant($"Standard shipping (2 kg): {context.Execute(parcel):0.00}"));

        Console.WriteLine("-- Switch algorithms without recreating the context --");
        context.Strategy = new ExpressShippingStrategy();
        Console.WriteLine(FormattableString.Invariant($"Express shipping (2 kg): {context.Execute(parcel):0.00}"));

        context.Strategy = standard;
        Console.WriteLine(FormattableString.Invariant($"Back to standard (2 kg): {context.Execute(parcel):0.00}"));
    }

    private sealed class Parcel
    {
        public Parcel(decimal weightInKilograms)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(weightInKilograms);
            WeightInKilograms = weightInKilograms;
        }

        public decimal WeightInKilograms { get; }
    }

    private sealed class StandardShippingStrategy : IStrategy<Parcel, decimal>
    {
        public decimal Execute(Parcel input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return 5m + input.WeightInKilograms * 1.5m;
        }
    }

    private sealed class ExpressShippingStrategy : IStrategy<Parcel, decimal>
    {
        public decimal Execute(Parcel input)
        {
            ArgumentNullException.ThrowIfNull(input);
            return 10m + input.WeightInKilograms * 3m;
        }
    }
}
