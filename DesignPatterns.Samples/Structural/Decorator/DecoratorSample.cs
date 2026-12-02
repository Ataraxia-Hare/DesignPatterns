using DesignPatterns.Structural;

namespace DesignPatterns.Samples.Structural;

public static class DecoratorSample
{
    public static void Run()
    {
        var text = new TextView("Attach responsibilities\nto an object\ndynamically");

        Console.WriteLine("-- Plain component --");
        Print(text);

        Console.WriteLine("-- Border around the text --");
        Print(new BorderDecorator(text));

        Console.WriteLine("-- Line numbers inside the border --");
        Print(new BorderDecorator(new LineNumberDecorator(text)));

        Console.WriteLine("-- Line numbers outside the border --");
        Print(new LineNumberDecorator(new BorderDecorator(text)));

        Console.WriteLine("-- The same decorator twice --");
        Print(new BorderDecorator(new BorderDecorator(text)));

        Console.WriteLine("-- Look through the layers --");
        IView decorated = new BorderDecorator(new LineNumberDecorator(text));
        var layers = Decorator<IView>.GetLayers(decorated).Select(layer => layer.GetType().Name);
        Console.WriteLine($"Layers: {string.Join(" -> ", layers)}");
        Console.WriteLine($"The decorated view is the text view: {ReferenceEquals(decorated, text)}");
        Console.WriteLine(
            $"The unwrapped view is the text view: {ReferenceEquals(Decorator<IView>.Unwrap(decorated), text)}");
    }

    // The client code only depends on IView; it cannot tell whether the view is decorated.
    private static void Print(IView view)
    {
        foreach (var line in view.Render())
        {
            Console.WriteLine(line);
        }
    }

    private interface IView
    {
        IReadOnlyList<string> Render();
    }

    private sealed class TextView : IView
    {
        private readonly string[] _lines;

        public TextView(string text)
        {
            _lines = text.Split('\n');
        }

        public IReadOnlyList<string> Render()
        {
            return _lines;
        }
    }

    private sealed class BorderDecorator : Decorator<IView>, IView
    {
        public BorderDecorator(IView view) : base(view)
        {
        }

        public IReadOnlyList<string> Render()
        {
            var lines = Component.Render();
            var width = lines.Max(line => line.Length);
            var edge = $"+{new string('-', width + 2)}+";

            return new[] { edge }
                .Concat(lines.Select(line => $"| {line.PadRight(width)} |"))
                .Append(edge)
                .ToList();
        }
    }

    private sealed class LineNumberDecorator : Decorator<IView>, IView
    {
        public LineNumberDecorator(IView view) : base(view)
        {
        }

        public IReadOnlyList<string> Render()
        {
            return Component.Render().Select((line, index) => $"{index + 1}: {line}").ToList();
        }
    }
}
