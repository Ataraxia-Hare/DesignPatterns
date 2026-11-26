using DesignPatterns.Creational;

namespace DesignPatterns.Samples.Creational;

public static class DirectorSample
{
    public static void Run()
    {
        var director = new CarDirector();

        // The same construction steps produce different representations, depending on the builder that is used.
        Console.WriteLine(director.ConstructSportsCar(new CarBuilder()));
        Console.WriteLine(director.ConstructSportsCar(new CarManualBuilder()));
        Console.WriteLine(director.ConstructCityCar(new CarBuilder()));
        Console.WriteLine(director.ConstructCityCar(new CarManualBuilder()));
    }

    // The steps are declared in an interface of their own, so the director does not depend on what is built.
    private interface ICarBuilder<out TProduct> : IBuilder<TProduct>
    {
        ICarBuilder<TProduct> SetSeats(int seats);

        ICarBuilder<TProduct> SetEngine(string engine);

        ICarBuilder<TProduct> AddGps();
    }

    private sealed class Car
    {
        public int Seats { get; set; }

        public string? Engine { get; set; }

        public bool HasGps { get; set; }

        public override string ToString()
        {
            return $"Car: {Seats} seats, {Engine} engine{(HasGps ? ", GPS" : string.Empty)}";
        }
    }

    private sealed class CarManual
    {
        public List<string> Sections { get; } = new();

        public override string ToString()
        {
            return $"Manual: {string.Join("; ", Sections)}";
        }
    }

    private sealed class CarBuilder : Builder<Car>, ICarBuilder<Car>
    {
        public ICarBuilder<Car> SetSeats(int seats)
        {
            Product.Seats = seats;
            return this;
        }

        public ICarBuilder<Car> SetEngine(string engine)
        {
            Product.Engine = engine;
            return this;
        }

        public ICarBuilder<Car> AddGps()
        {
            Product.HasGps = true;
            return this;
        }

        protected override Car CreateProduct()
        {
            return new Car();
        }
    }

    private sealed class CarManualBuilder : Builder<CarManual>, ICarBuilder<CarManual>
    {
        public ICarBuilder<CarManual> SetSeats(int seats)
        {
            Product.Sections.Add($"adjust the {seats} seats");
            return this;
        }

        public ICarBuilder<CarManual> SetEngine(string engine)
        {
            Product.Sections.Add($"start the {engine} engine");
            return this;
        }

        public ICarBuilder<CarManual> AddGps()
        {
            Product.Sections.Add("use the GPS");
            return this;
        }

        protected override CarManual CreateProduct()
        {
            return new CarManual();
        }
    }

    private sealed class CarDirector
    {
        public TProduct ConstructSportsCar<TProduct>(ICarBuilder<TProduct> builder)
        {
            // Start from a clean builder, in case parts of an abandoned product are left in it.
            builder.Reset();
            return builder.SetSeats(2).SetEngine("V8").AddGps().Build();
        }

        public TProduct ConstructCityCar<TProduct>(ICarBuilder<TProduct> builder)
        {
            builder.Reset();
            return builder.SetSeats(4).SetEngine("electric").Build();
        }
    }
}
