using DesignPatterns.Behavioral;

namespace DesignPatterns.Samples.Behavioral;

public static class VisitorSample
{
    public static void Run()
    {
        IVisitable<IShapeVisitor>[] shapes = [new Circle(2), new Rectangle(3, 4)];
        var description = new DescriptionVisitor();
        var area = new AreaVisitor();

        Console.WriteLine("-- Describe different shapes through one element contract --");
        foreach (var shape in shapes)
        {
            shape.Accept(description);
        }

        foreach (var line in description.Descriptions)
        {
            Console.WriteLine(line);
        }

        Console.WriteLine("-- Add an area operation without changing the shapes --");
        foreach (var shape in shapes)
        {
            shape.Accept(area);
        }

        Console.WriteLine(FormattableString.Invariant($"Total area: {area.TotalArea:F2}"));
    }

    private interface IShapeVisitor : IVisitor<Circle>, IVisitor<Rectangle>
    {
    }

    private sealed class Circle : Visitable<IShapeVisitor>
    {
        public Circle(int radius)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(radius);
            Radius = radius;
        }

        public int Radius { get; }

        protected override void OnAccept(IShapeVisitor visitor)
        {
            visitor.Visit(this);
        }
    }

    private sealed class Rectangle : Visitable<IShapeVisitor>
    {
        public Rectangle(int width, int height)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
            Width = width;
            Height = height;
        }

        public int Width { get; }

        public int Height { get; }

        protected override void OnAccept(IShapeVisitor visitor)
        {
            visitor.Visit(this);
        }
    }

    private sealed class DescriptionVisitor : IShapeVisitor
    {
        public List<string> Descriptions { get; } = [];

        public void Visit(Circle element)
        {
            ArgumentNullException.ThrowIfNull(element);
            Descriptions.Add($"Circle (radius: {element.Radius})");
        }

        public void Visit(Rectangle element)
        {
            ArgumentNullException.ThrowIfNull(element);
            Descriptions.Add($"Rectangle (width: {element.Width}, height: {element.Height})");
        }
    }

    private sealed class AreaVisitor : IShapeVisitor
    {
        public double TotalArea { get; private set; }

        public void Visit(Circle element)
        {
            ArgumentNullException.ThrowIfNull(element);
            TotalArea += Math.PI * element.Radius * element.Radius;
        }

        public void Visit(Rectangle element)
        {
            ArgumentNullException.ThrowIfNull(element);
            TotalArea += (double)element.Width * element.Height;
        }
    }
}
