using DesignPatterns.Structural;

namespace DesignPatterns.Samples.Structural;

public static class CompositeSample
{
    public static void Run()
    {
        var root = new Folder("workspace");
        var documents = new Folder("documents");
        var source = new Folder("source");
        root.Add(documents);
        root.Add(source);
        documents.Add(new FileItem("guide.txt", 12));
        documents.Add(new FileItem("notes.txt", 8));
        source.Add(new FileItem("Program.cs", 15));
        source.Add(new FileItem("README.md", 5));

        Console.WriteLine("-- File system hierarchy --");
        root.Print(string.Empty);
        Console.WriteLine($"Total size: {root.Size} KB");

        try
        {
            source.Add(root);
        }
        catch (ArgumentException exception)
        {
            Console.WriteLine($"Cycle rejected: {exception.Message}");
        }

        Console.WriteLine($"Size after rejected change: {root.Size} KB");
    }

    private interface IFileSystemItem
    {
        string Name { get; }

        int Size { get; }

        void Print(string indent);
    }

    private sealed class FileItem : IFileSystemItem
    {
        public FileItem(string name, int size)
        {
            Name = name;
            Size = size;
        }

        public string Name { get; }

        public int Size { get; }

        public void Print(string indent)
        {
            Console.WriteLine($"{indent}{Name} ({Size} KB)");
        }
    }

    private sealed class Folder : Composite<IFileSystemItem>, IFileSystemItem
    {
        public Folder(string name)
        {
            Name = name;
        }

        public string Name { get; }

        public int Size
        {
            get { return Children.Sum(child => child.Size); }
        }

        public void Print(string indent)
        {
            Console.WriteLine($"{indent}{Name}/ ({Size} KB)");
            foreach (var child in Children)
            {
                child.Print(indent + "  ");
            }
        }
    }
}
