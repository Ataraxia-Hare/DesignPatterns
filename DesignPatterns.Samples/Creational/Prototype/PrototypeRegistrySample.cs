using DesignPatterns.Creational;

namespace DesignPatterns.Samples.Creational;

public static class PrototypeRegistrySample
{
    private const int ThreadCount = 8;

    public static void Run()
    {
        // Each variation is a preconfigured instance registered under a key, so adding one does not need a new class.
        var palette = new PrototypeRegistry<string, Shape>();
        palette.Register("small-circle", new Circle("red", 5));
        palette.Register("large-circle", new Circle("blue", 50));
        palette.Register("square", new Square("green", 20));

        ShowRegisteredPrototypes(palette);
        ShowCustomizedClone(palette);
        ShowUnknownKey(palette);
        ShowReplacedPrototype(palette);
        ShowConcurrentCreation(palette);
    }

    private static void ShowRegisteredPrototypes(PrototypeRegistry<string, Shape> palette)
    {
        Console.WriteLine("-- Create from registered prototypes --");
        Console.WriteLine($"Registered prototypes: {palette.Count}");

        // The caller only knows the key and the Shape base type; the registry returns a copy of the concrete prototype.
        foreach (var key in new[] { "small-circle", "large-circle", "square" })
        {
            Console.WriteLine($"{key}: {palette.Create(key)}");
        }
    }

    private static void ShowCustomizedClone(PrototypeRegistry<string, Shape> palette)
    {
        Console.WriteLine("-- Customize a clone --");

        var badge = palette.Create("small-circle");
        badge.Color = "gold";

        Console.WriteLine($"Customized clone: {badge}");
        Console.WriteLine($"Next clone of small-circle: {palette.Create("small-circle")}");
    }

    private static void ShowUnknownKey(PrototypeRegistry<string, Shape> palette)
    {
        Console.WriteLine("-- Unknown key --");

        if (palette.TryCreate("hexagon", out var hexagon))
        {
            Console.WriteLine($"TryCreate: {hexagon}");
        }
        else
        {
            Console.WriteLine("TryCreate: no prototype is registered for hexagon.");
        }

        try
        {
            palette.Create("hexagon");
        }
        catch (KeyNotFoundException exception)
        {
            Console.WriteLine($"Create threw KeyNotFoundException: {exception.Message}");
        }
    }

    private static void ShowReplacedPrototype(PrototypeRegistry<string, Shape> palette)
    {
        Console.WriteLine("-- Replace a prototype --");

        var before = palette.Create("small-circle");
        palette.Register("small-circle", new Circle("black", 3));
        var after = palette.Create("small-circle");

        Console.WriteLine($"Clone made before the replacement: {before}");
        Console.WriteLine($"Clone made after the replacement: {after}");
    }

    private static void ShowConcurrentCreation(PrototypeRegistry<string, Shape> palette)
    {
        Console.WriteLine("-- Concurrent creation --");

        var clones = new Shape[ThreadCount];
        using var startSignal = new Barrier(ThreadCount);

        var threads = Enumerable.Range(0, ThreadCount)
            .Select(index => new Thread(() =>
            {
                // Release all threads at the same time so they clone the same prototype together.
                startSignal.SignalAndWait();
                clones[index] = palette.Create("large-circle");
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

        Console.WriteLine($"Threads cloning concurrently: {ThreadCount}");
        Console.WriteLine($"Distinct clones observed: {clones.Distinct().Count()}");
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

        public override string ToString()
        {
            return $"{Color} circle with radius {Radius}";
        }
    }

    private sealed class Square : Shape
    {
        public Square(string color, int side) : base(color)
        {
            Side = side;
        }

        public int Side { get; }

        public override string ToString()
        {
            return $"{Color} square with side {Side}";
        }
    }
}
