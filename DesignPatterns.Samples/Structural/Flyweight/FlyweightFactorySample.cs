using DesignPatterns.Structural;

namespace DesignPatterns.Samples.Structural;

public static class FlyweightFactorySample
{
    public static void Run()
    {
        Console.WriteLine("Flyweight pattern with a strong pool:");

        var createdKinds = 0;
        var concreteFactory = new FlyweightFactory<(string Name, string Color, string Texture), ITreeKind>(key =>
        {
            Interlocked.Increment(ref createdKinds);
            return new TreeKind(key.Name, key.Color, key.Texture);
        });
        IFlyweightFactory<(string Name, string Color, string Texture), ITreeKind> factory = concreteFactory;
        var kinds = new[]
        {
            (Name: "oak", Color: "green", Texture: "rough bark"),
            (Name: "pine", Color: "dark green", Texture: "scaly bark"),
            (Name: "birch", Color: "yellow", Texture: "pale bark"),
        };
        var trees = new Tree[1_000];

        Parallel.For(0, trees.Length, index =>
        {
            var kind = kinds[index % kinds.Length];
            var flyweight = factory.GetFlyweight(kind);
            trees[index] = new Tree(index % 100, index / 100, flyweight);
        });

        Console.WriteLine($"Trees planted: {trees.Length}");
        Console.WriteLine($"Tree kinds created: {createdKinds}");
        Console.WriteLine(trees[0].Render());
        Console.WriteLine(trees[3].Render());
        Console.WriteLine($"Same oak flyweight: {ReferenceEquals(trees[0].Kind, trees[3].Kind)}");
    }

    private interface ITreeKind
    {
        string Name { get; }

        string RenderAt(int x, int y);
    }

    private sealed class TreeKind : ITreeKind
    {
        public TreeKind(string name, string color, string texture)
        {
            Name = name;
            Color = color;
            Texture = texture;
        }

        public string Color { get; }

        public string Texture { get; }

        public string Name { get; }

        public string RenderAt(int x, int y)
        {
            return $"{Color} {Name} with {Texture} at ({x}, {y})";
        }
    }

    private sealed class Tree
    {
        private readonly ITreeKind _kind;
        private readonly int _x;
        private readonly int _y;

        public Tree(int x, int y, ITreeKind kind)
        {
            _x = x;
            _y = y;
            _kind = kind;
        }

        public ITreeKind Kind
        {
            get { return _kind; }
        }

        public string Render()
        {
            return _kind.RenderAt(_x, _y);
        }
    }
}
