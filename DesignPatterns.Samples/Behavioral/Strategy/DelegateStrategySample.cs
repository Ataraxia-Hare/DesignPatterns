using DesignPatterns.Behavioral;

namespace DesignPatterns.Samples.Behavioral;

public static class DelegateStrategySample
{
    public static void Run()
    {
        var context = new StrategyContext<decimal, decimal>(
            new DelegateStrategy<decimal, decimal>(subtotal => subtotal));

        Console.WriteLine("-- Supply pricing algorithms as delegates --");
        Console.WriteLine(FormattableString.Invariant($"Regular price: {context.Execute(100m):0.00}"));

        context.Strategy = new DelegateStrategy<decimal, decimal>(subtotal => subtotal * 0.9m);
        Console.WriteLine(FormattableString.Invariant($"Ten percent discount: {context.Execute(100m):0.00}"));

        var discount = 15m;
        context.Strategy = new DelegateStrategy<decimal, decimal>(subtotal => Math.Max(0m, subtotal - discount));
        Console.WriteLine(FormattableString.Invariant($"Fixed discount (15): {context.Execute(100m):0.00}"));

        discount = 25m;
        Console.WriteLine(FormattableString.Invariant($"Updated captured discount (25): {context.Execute(100m):0.00}"));
        Console.WriteLine(FormattableString.Invariant($"Discount capped at subtotal: {context.Execute(10m):0.00}"));
    }
}
