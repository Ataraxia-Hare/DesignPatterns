using DesignPatterns.Creational;

namespace DesignPatterns.Samples.Creational;

public static class BuilderSample
{
    public static void Run()
    {
        var builder = new PizzaBuilder();

        // The steps are chained, and Build completes the pizza.
        var margherita = builder.WithSize(PizzaSize.Medium).AddTopping("mozzarella").AddTopping("basil").Build();
        Console.WriteLine($"Built: {margherita}");

        // Build resets the builder, so the same builder starts the next pizza from scratch.
        var pepperoni = builder.WithSize(PizzaSize.Large).AddTopping("pepperoni").Build();
        Console.WriteLine($"Built: {pepperoni}");

        // A pizza without a size is rejected, but the builder keeps the toppings supplied so far.
        builder.AddTopping("mushrooms");
        try
        {
            builder.Build();
        }
        catch (InvalidOperationException exception)
        {
            Console.WriteLine($"Rejected: {exception.Message}");
        }

        Console.WriteLine($"Built: {builder.WithSize(PizzaSize.Small).Build()}");

        // Reset discards the parts supplied so far.
        builder.WithSize(PizzaSize.Large).AddTopping("anchovies").Reset();
        Console.WriteLine($"Built: {builder.WithSize(PizzaSize.Small).Build()}");
    }

    private enum PizzaSize
    {
        Small,
        Medium,
        Large,
    }

    private sealed class Pizza
    {
        public Pizza(PizzaSize size, IReadOnlyList<string> toppings)
        {
            Size = size;
            Toppings = toppings;
        }

        public PizzaSize Size { get; }

        public IReadOnlyList<string> Toppings { get; }

        public override string ToString()
        {
            var toppings = Toppings.Count == 0 ? "no toppings" : string.Join(", ", Toppings);
            return $"{Size} pizza with {toppings}";
        }
    }

    private sealed class PizzaBuilder : Builder<Pizza>
    {
        private readonly List<string> _toppings = new();
        private PizzaSize? _size;

        public PizzaBuilder WithSize(PizzaSize size)
        {
            _size = size;
            return this;
        }

        public PizzaBuilder AddTopping(string topping)
        {
            _toppings.Add(topping);
            return this;
        }

        protected override Pizza CreateProduct()
        {
            // The pizza is immutable, so it is assembled from the parts supplied by the steps once Build is called.
            if (_size == null)
            {
                throw new InvalidOperationException("A pizza needs a size.");
            }

            return new Pizza(_size.Value, _toppings.ToArray());
        }

        protected override void OnReset()
        {
            _size = null;
            _toppings.Clear();
        }
    }
}
